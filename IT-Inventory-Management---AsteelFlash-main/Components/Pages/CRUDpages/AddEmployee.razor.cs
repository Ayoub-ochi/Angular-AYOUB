using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Components.Web;
using Radzen;

namespace ITStockM.Components.Pages.CRUDpages;

public partial class AddEmployee
{
    [Inject]
    protected DialogService DialogService { get; set; }

    [Inject]
    public ITStockManagmentService ITStockManagmentService { get; set; }

    protected bool errorVisible;
    protected Models.ITStockManagment.Employee employee;

    protected override void OnInitialized()
    {
        employee = new Models.ITStockManagment.Employee
        {
            FullName = "",
            Email = "",
            Password = "",
            Post = "",
            PhoneNumber = "",
            Service = "",
            TutorialCompleted = false
        };
    }

    protected async Task FormSubmit()
    {
        try
        {
            errorVisible = false;
            await ITStockManagmentService.CreateEmployee(employee);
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
