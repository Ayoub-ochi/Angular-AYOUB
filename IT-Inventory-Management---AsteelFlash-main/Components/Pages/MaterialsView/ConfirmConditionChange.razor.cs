using ITStockM.Models.ITStockManagment;
using Microsoft.AspNetCore.Components;
using Radzen;
using Radzen.Blazor;

namespace ITStockM.Components.Pages.MaterialsView
{
    public partial class ConfirmConditionChange
    {
        [Inject]
        protected DialogService DialogService { get; set; }
        [Inject]
        protected NotificationService NotificationService { get; set; }
        [Inject]
        public ITStockManagmentService ITStockManagmentService { get; set; }

        [Parameter]
        public int MaxQte { get; set; }

        [Parameter]
        public bool HasSN { get; set; }

        [Parameter]
        public List<Materiel> materiels { get; set; }

        [Parameter]
        public string CurrentCondition { get; set; }


        protected int Qte = 1;

        protected List<string> options ;

        protected string selectedOption;
        private List<RadzenDropDownDataGrid<Materiel>> myDropDowns;
        protected List<Materiel?> previouslySelectedMateriels;

       
        protected List<MatList> listMaterials;


        protected override async Task OnInitializedAsync()
        {
            if (CurrentCondition == "IT")
            {
                options = new List<string> { "À réparer", "Irréparable" };
            }
            else
            {
                options = new List<string> { "Réparé", "Irréparable" };
            }

                listMaterials = new List<MatList>();
            previouslySelectedMateriels = new List<Materiel?>();
            listMaterials.Add(new MatList {});
            previouslySelectedMateriels.Add(null);
            myDropDowns = new List<RadzenDropDownDataGrid<Materiel>>();
            myDropDowns.Add(new RadzenDropDownDataGrid<Materiel>());
        }

        private async void deleteMaterial(int i)
        {
            listMaterials.RemoveAt(i);
            if (previouslySelectedMateriels[i] != null)
            {
                materiels.Add(previouslySelectedMateriels[i]);
            }

            myDropDowns.RemoveAt(i);
            for (int j = 0; j < myDropDowns.Count; j++)
            {
                await myDropDowns[j].Reload();
            }
        }

        protected async void RemoveMatOnSelect(object e, int i)
        {
            var newSelection = e as Materiel;

            if (newSelection != null)
            {

                var materialToRemove = materiels.FirstOrDefault(m => m.Id == newSelection.Id);
                if (materialToRemove != null)
                {
                    materiels.Remove(materialToRemove);
                }

             
                if (previouslySelectedMateriels[i] != null)
                {
                    
                    if (!materiels.Any(m => m.Id == previouslySelectedMateriels[i].Id))
                    {
                        materiels.Add(previouslySelectedMateriels[i]);
                    }
                }

               
                previouslySelectedMateriels[i] = newSelection;
            }
            else 
            {
               
                if (previouslySelectedMateriels[i] != null)
                {
                    
                    if (!materiels.Any(m => m.Id == previouslySelectedMateriels[i].Id))
                    {
                        materiels.Add(previouslySelectedMateriels[i]);
                    }
                    previouslySelectedMateriels[i] = null;
                }
            }
            for (int j = 0; j < myDropDowns.Count; j++)
            {
                await myDropDowns[j].Reload();
            }
            await InvokeAsync(StateHasChanged);
        }


        protected void addMaterial()
        {
            if (listMaterials.Count >= materiels.Count)
            {
                NotificationService.Notify(new NotificationMessage
                {
                    Severity = NotificationSeverity.Warning,
                   
                    Detail = "Plus aucun matériel disponible",
                    Duration = 4000
                });
                return;
            }
            else
            {
                listMaterials.Add(new MatList { });
                previouslySelectedMateriels.Add(null);
                myDropDowns.Add(new RadzenDropDownDataGrid<Materiel>());
            }
        }

        protected async void submit()
        {
            if (HasSN)
            {
               
                foreach (var item in listMaterials)
                {



                    if (selectedOption == "À réparer")
                    {
                       
                        item.Materiel.QuantityITStock = item.Materiel.QuantityITStock - Qte;
                        item.Materiel.Repairing_Quantity = item.Materiel.Repairing_Quantity + Qte;
                        await ITStockManagmentService.UpdateMateriel(item.Materiel.Id,item.Materiel);

                    }
                    else if (selectedOption == "Réparé")
                    {
                        
                        item.Materiel.Repairing_Quantity = item.Materiel.Repairing_Quantity - Qte;
                        item.Materiel.QuantityITStock = item.Materiel.QuantityITStock + Qte;
                        await ITStockManagmentService.UpdateMateriel(item.Materiel.Id, item.Materiel);
                    }
                    else
                    {
                        if (CurrentCondition == "IT")
                        {
                            
                            item.Materiel.QuantityITStock = item.Materiel.QuantityITStock - Qte;
                            item.Materiel.IrreparableQuantity = item.Materiel.IrreparableQuantity + Qte;
                            await ITStockManagmentService.UpdateMateriel(item.Materiel.Id, item.Materiel);
                        }
                        else
                        {
                            
                            item.Materiel.Repairing_Quantity = item.Materiel.Repairing_Quantity - Qte;
                            item.Materiel.IrreparableQuantity = item.Materiel.IrreparableQuantity + Qte;
                            await ITStockManagmentService.UpdateMateriel(item.Materiel.Id, item.Materiel);
                        }
                    }

                }

                

            }
            else
            {
                var mat = materiels.FirstOrDefault();

                

                if (selectedOption == "À réparer")
                {
                   
                    mat.QuantityITStock = mat.QuantityITStock - Qte;
                    mat.Repairing_Quantity = mat.Repairing_Quantity + Qte;
                    await ITStockManagmentService.UpdateMateriel(mat.Id, mat);
                }
                else if (selectedOption == "Réparé")
                {
                    
                    mat.Repairing_Quantity = mat.Repairing_Quantity - Qte;
                    mat.QuantityITStock = mat.QuantityITStock + Qte;
                    await ITStockManagmentService.UpdateMateriel(mat.Id, mat);
                }
                else
                {
                    if (CurrentCondition == "IT")
                    {
                        
                        mat.QuantityITStock = mat.QuantityITStock - Qte;
                        mat.IrreparableQuantity = mat.IrreparableQuantity + Qte;
                        await ITStockManagmentService.UpdateMateriel(mat.Id, mat);
                    }
                    else
                    {
                  
                        mat.Repairing_Quantity = mat.Repairing_Quantity - Qte;
                        mat.IrreparableQuantity = mat.IrreparableQuantity + Qte;
                        await ITStockManagmentService.UpdateMateriel(mat.Id, mat);
                    }
                }
               
            }
            DialogService.Close(true);
        }

    }
    public class MatList
    {
        public Materiel Materiel { get; set; }
        


    }
}
