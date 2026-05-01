using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Components.Web;
using Microsoft.EntityFrameworkCore;
using Radzen;
using Radzen.Blazor;

namespace ITStockM.Components.Pages.CRUDpages;

public partial class Employees
{
    [Inject]
    protected DialogService DialogService { get; set; }

    [Inject]
    protected NotificationService NotificationService { get; set; }

    [Inject]
    public ITStockManagmentService ITStockManagmentService { get; set; }

    protected IEnumerable<Models.ITStockManagment.Employee> employees = Array.Empty<Models.ITStockManagment.Employee>();

    protected RadzenDataGrid<Models.ITStockManagment.Employee> grid0;

    protected string search = "";

    private async Task LoadEmployeesAsync()
    {
        var q = await ITStockManagmentService.GetEmployees(new Query
        {
            Filter = @"i => i.FullName.Contains(@0) || i.Email.Contains(@0) || i.Password.Contains(@0) || i.Post.Contains(@0) || i.PhoneNumber.Contains(@0) || i.Service.Contains(@0)",
            FilterParameters = new object[] { search }
        });
        employees = q.ToList();
    }

    protected async Task Search(ChangeEventArgs args)
    {
        search = $"{args.Value}";
        if (grid0 != null)
        {
            await grid0.GoToPage(0);
        }

        await LoadEmployeesAsync();
    }

    protected override async Task OnInitializedAsync()
    {
        await LoadEmployeesAsync();
    }

    protected async Task AddButtonClick(MouseEventArgs args)
    {
        var options = new DialogOptions
        {
            Style = "min-width: 560px; max-width: 95vw;",
            CloseDialogOnOverlayClick = true,
            Resizable = true,
            Draggable = true
        };
        await DialogService.OpenAsync<AddEmployee>("Ajouter un employé", null, options);
        await LoadEmployeesAsync();
        if (grid0 != null)
        {
            await grid0.Reload();
        }
    }

    protected async Task EditRow(DataGridRowMouseEventArgs<Models.ITStockManagment.Employee> args)
    {
        var options = new DialogOptions
        {
            Style = "min-width: 560px; max-width: 95vw;",
            CloseDialogOnOverlayClick = true,
            Resizable = true,
            Draggable = true
        };
        await DialogService.OpenAsync<EditEmployee>(
            "Modifier l’employé",
            new Dictionary<string, object> { { "Id", args.Data.Id } },
            options);
        await LoadEmployeesAsync();
        if (grid0 != null)
        {
            await grid0.Reload();
        }
    }

    protected async Task GridDeleteButtonClick(MouseEventArgs args, Models.ITStockManagment.Employee emp)
    {
        try
        {
            if (await DialogService.Confirm($"Supprimer {emp.FullName} ? (Impossible s’il existe des demandes, affectations ou bons liés.)", "Confirmation") != true)
            {
                return;
            }

            await ITStockManagmentService.DeleteEmployee(emp.Id);
            await LoadEmployeesAsync();
            if (grid0 != null)
            {
                await grid0.Reload();
            }

            NotificationService.Notify(new NotificationMessage
            {
                Severity = NotificationSeverity.Success,
                Summary = "Employé supprimé",
                Duration = 4000
            });
        }
        catch (DbUpdateException)
        {
            NotificationService.Notify(new NotificationMessage
            {
                Severity = NotificationSeverity.Error,
                Summary = "Suppression impossible",
                Detail = "Cet employé est lié à des demandes, affectations ou bons de livraison. Retirez ces liens avant de supprimer.",
                Duration = 8000
            });
        }
        catch (Exception)
        {
            NotificationService.Notify(new NotificationMessage
            {
                Severity = NotificationSeverity.Error,
                Summary = "Erreur",
                Detail = "Impossible de supprimer l’employé.",
                Duration = 6000
            });
        }
    }

    protected async Task ExportClick(RadzenSplitButtonItem args)
    {
        if (args?.Value == "csv")
        {
            await ITStockManagmentService.ExportEmployeesToCSV(new Query
            {
                Filter = $"{(string.IsNullOrEmpty(grid0.Query.Filter) ? "true" : grid0.Query.Filter)}",
                OrderBy = $"{grid0.Query.OrderBy}",
                Expand = "",
                Select = string.Join(",", grid0.ColumnsCollection.Where(c => c.GetVisible() && !string.IsNullOrEmpty(c.Property)).Select(c => c.Property.Contains(".") ? c.Property + " as " + c.Property.Replace(".", "") : c.Property))
            }, "Employees");
        }

        if (args == null || args.Value == "xlsx")
        {
            await ITStockManagmentService.ExportEmployeesToExcel(new Query
            {
                Filter = $"{(string.IsNullOrEmpty(grid0.Query.Filter) ? "true" : grid0.Query.Filter)}",
                OrderBy = $"{grid0.Query.OrderBy}",
                Expand = "",
                Select = string.Join(",", grid0.ColumnsCollection.Where(c => c.GetVisible() && !string.IsNullOrEmpty(c.Property)).Select(c => c.Property.Contains(".") ? c.Property + " as " + c.Property.Replace(".", "") : c.Property))
            }, "Employees");
        }
    }
}
