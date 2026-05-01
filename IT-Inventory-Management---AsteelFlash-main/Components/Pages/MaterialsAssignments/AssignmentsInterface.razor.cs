using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Components.Web;
using Microsoft.AspNetCore.Components.Server.ProtectedBrowserStorage;
using Microsoft.JSInterop;
using Radzen;
using Radzen.Blazor;
using ITStockM.Components.Pages.CRUDpages;

namespace ITStockM.Components.Pages.MaterialsAssignments
{
    public partial class AssignmentsInterface
    {
        [Inject]
        protected DialogService DialogService { get; set; }

        [Inject]
        protected NotificationService NotificationService { get; set; }

        [Inject]
        protected ProtectedLocalStorage LocalStorage { get; set; }

        [Inject]
        public ITStockManagmentService ITStockManagmentService { get; set; }

        protected List<Models.ITStockManagment.AssignmentMateriel> assignmentMateriels;

        protected RadzenDataGrid<Models.ITStockManagment.AssignmentMateriel> grid0;

        protected int stockLeft;

        protected int activeAssignments;

        protected int totalAssignments;

        protected string search = "";

        protected string userAuth = "";

        protected bool CanManageAssignmentMaterials => userAuth == "SuperAdmin";
        protected bool CanAddAssignments => userAuth == "SuperAdmin" || userAuth == "Admin";

        protected override async Task OnInitializedAsync()
        {
            userAuth = (await LocalStorage.GetAsync<UserSession>("UserSession")).Value.Role;
            assignmentMateriels = (await ITStockManagmentService.GetAssignmentMateriels(new Query { Expand = "Materiel,Assignment " })).ToList();

            //Count total assignments
            totalAssignments = assignmentMateriels.Where(assm => assm.Qte != 0 && assm.Assignment.RestoreDate == null ).Count();

            //Specify the assignments only
            assignmentMateriels = assignmentMateriels.Where(assm => assm.Assignment.OnMission == false &&  assm.Assignment.AssignedTo != 6 && assm.Qte != 0).OrderByDescending(assm => assm.Assignment.Date).ToList();
            activeAssignments = assignmentMateriels.Count();

            var mats = await ITStockManagmentService.GetMateriels(new Query { });

            stockLeft = mats.Where(m => m.QuantityITStock != 0 || m.QuantityPDRStock != 0).Sum(m => m.QuantityPDRStock + m.QuantityITStock);

            



        }

        protected async Task AddButtonClick(MouseEventArgs args)
        {
            var options = new DialogOptions
            {
                Style = "min-width: 800px;", 
                CssClass = "dialog-animation",
                CloseDialogOnOverlayClick = true,
                Resizable = true,
                Draggable = true,
                CloseDialogOnEsc = true
            };


            var result = await DialogService.OpenAsync<AddMaterialsAssignments>("", null, options);
            if (result != null)
            {
                NotificationService.Notify(new NotificationMessage
                {
                    Severity = NotificationSeverity.Success,
                    Summary = "Succès",
                    Detail = "Affectation ajoutée avec succès",
                    Duration = 4000
                });
            }
            await OnInitializedAsync();
            StateHasChanged();



        }

        protected async Task AddMaterialClick(MouseEventArgs args)
        {
            var options = new DialogOptions
            {
                Style = "min-width: 600px;",
                CssClass = "dialog-animation",
                CloseDialogOnOverlayClick = true,
                Resizable = true,
                Draggable = true,
                CloseDialogOnEsc = true
            };

            var result = await DialogService.OpenAsync<AddMateriel>("Add Material", null, options);
            if (result != null)
            {
                NotificationService.Notify(new NotificationMessage
                {
                    Severity = NotificationSeverity.Success,
                    Summary = "Succès",
                    Detail = "Matériel ajouté avec succès",
                    Duration = 4000
                });
            }

            await OnInitializedAsync();
            StateHasChanged();
        }

        
        protected async Task ExportClick(RadzenSplitButtonItem args)
        {
            var query = new Query
            {
                Filter = "assm => assm.Assignment.OnMission == false && assm.Assignment.RestoreDate == null && assm.Assignment.AssignedTo != 6",
                Select = "Materiel.MaterielName, Qte, Assignment.Employee.FullName, Assignment.AssignedEmployee.FullName, Assignment.Project.ProjectName, Assignment.Date"
            };

            if (args?.Value == "csv")
            {
                await ITStockManagmentService.ExportAssignmentMaterielsToCSV(query, "Assignments");
            }

            if (args == null || args.Value == "xlsx")
            {
                await ITStockManagmentService.ExportAssignmentMaterielsToExcel(query, "Assignments");
            }
        }

        protected async Task Search(ChangeEventArgs args)
        {
            search = $"{args.Value}".ToLower();

            await grid0.GoToPage(0);
            var assm = (await ITStockManagmentService.GetAssignmentMateriels(new Query { Expand = "Materiel,Assignment " })).Where(assm => assm.Assignment.OnMission == false && assm.Assignment.AssignedTo != 6 && assm.Qte != 0).ToList();
            assignmentMateriels = assm.Where(assignmentMateriels => assignmentMateriels.Assignment.AssignedTo != 6 && (assignmentMateriels.Materiel.Type.Contains(search, StringComparison.CurrentCultureIgnoreCase) || assignmentMateriels.Materiel.MaterielName.Contains(search, StringComparison.CurrentCultureIgnoreCase) || assignmentMateriels.Assignment.Employee.FullName.Contains(search, StringComparison.CurrentCultureIgnoreCase) || (assignmentMateriels.Materiel.SerialNumber != null && assignmentMateriels.Materiel.SerialNumber.Contains(search, StringComparison.CurrentCultureIgnoreCase)) || (assignmentMateriels.Assignment.AssignedEmployee != null && assignmentMateriels.Assignment.AssignedEmployee.FullName.Contains(search, StringComparison.CurrentCultureIgnoreCase)) || (assignmentMateriels.Assignment.Project!=null && assignmentMateriels.Assignment.Project.ProjectName.Contains(search, StringComparison.CurrentCultureIgnoreCase)))).ToList();
        }




        protected async Task AssignmentDetails(Models.ITStockManagment.AssignmentMateriel assignmentMateriel)
        {
            var options = new DialogOptions
            {
                Style = "min-width: 600px;", 
                CssClass = "dialog-animation",
                CloseDialogOnOverlayClick = true,
                Resizable = true,
                Draggable = true,
                CloseDialogOnEsc = true
            };


            bool? isReturned = await DialogService.OpenAsync<MaterialsAssignmentsDetails>("", new Dictionary<string, object> { { "AssignmentMateriel", assignmentMateriel } }, options);
            if (isReturned==true)
            {
                assignmentMateriels.Remove(assignmentMateriel);
                
               
                await grid0.Reload();
            }
           
            
        }

        protected async Task EditAssignmentMaterial(Models.ITStockManagment.AssignmentMateriel assignmentMateriel)
        {
            var updated = await DialogService.OpenAsync<EditAssignmentMateriel>(
                "Edit Assignment Material",
                new Dictionary<string, object>
                {
                    { "MaterielId", assignmentMateriel.MaterielId },
                    { "AssignmentId", assignmentMateriel.AssignmentId }
                });

            if (updated != null)
            {
                await OnInitializedAsync();
                StateHasChanged();
            }
        }

        protected async Task EditAssignmentMaterialRow(DataGridRowMouseEventArgs<Models.ITStockManagment.AssignmentMateriel> args)
        {
            if (!CanManageAssignmentMaterials || args?.Data == null)
            {
                return;
            }

            await EditAssignmentMaterial(args.Data);
        }

        protected async Task DeleteAssignmentMaterial(Models.ITStockManagment.AssignmentMateriel assignmentMateriel)
        {
            try
            {
                if (await DialogService.Confirm("Êtes-vous sûr de vouloir supprimer cette affectation matériel ?") == true)
                {
                    var deleted = await ITStockManagmentService.DeleteAssignmentMateriel(assignmentMateriel.MaterielId, assignmentMateriel.AssignmentId);
                    if (deleted != null)
                    {
                        assignmentMateriels.Remove(assignmentMateriel);
                        await grid0.Reload();
                    }
                }
            }
            catch
            {
                NotificationService.Notify(new NotificationMessage
                {
                    Severity = NotificationSeverity.Error,
                    Summary = "Erreur",
                    Detail = "Impossible de supprimer l'affectation matériel."
                });
            }
        }

    }
}