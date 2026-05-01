using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Components.Web;
using Radzen;

namespace ITStockM.Components.Pages.CRUDpages;

public partial class EditEmployee
{
    [Inject]
    protected DialogService DialogService { get; set; }

    [Inject]
    public ITStockManagmentService ITStockManagmentService { get; set; }

    [Parameter]
    public int Id { get; set; }

    protected bool errorVisible;
    protected Models.ITStockManagment.Employee employee;

    protected override async Task OnInitializedAsync()
    {
        employee = await ITStockManagmentService.GetEmployeeById(Id);
    }

    protected async Task FormSubmit()
    {
        try
        {
            errorVisible = false;
            await ITStockManagmentService.UpdateEmployee(Id, employee);
            DialogService.Close(employee);
        }
        catch
        {
            errorVisible = true;
        }
    }

    protected void CancelButtonClick(MouseEventArgs args)
    {
        DialogService.Close(null);
    }
}
