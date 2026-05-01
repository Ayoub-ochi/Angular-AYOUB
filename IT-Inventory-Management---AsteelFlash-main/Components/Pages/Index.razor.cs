using System.Globalization;
using System.Security.Claims;
using ITStockM.Models.ITStockManagment;
using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Components.Authorization;
using Microsoft.AspNetCore.Components.Server.ProtectedBrowserStorage;

using Radzen;


namespace ITStockM.Components.Pages
{
    public partial class Index
    {

        [Inject]
        protected NavigationManager NavigationManager { get; set; }
        [Inject]
        public ITStockManagmentService ITStockManagmentService { get; set; }
        [Inject]
        protected ProtectedLocalStorage LocalStorage { get; set; }

        [Inject]
        protected AuthenticationStateProvider AuthenticationStateProvider { get; set; }

        protected static readonly CultureInfo FrCulture = new("fr-FR");

        protected string TodayLongDateFr => DateTime.Now.ToString("dddd d MMMM yyyy", FrCulture);

        private List<string> months = new()
        {
            "janv.", "févr.", "mars", "avr.", "mai", "juin",
            "juil.", "août", "sept.", "oct.", "nov.", "déc."
        };

        protected int totalMaterial;

        protected double totalMaterialAugment;

        protected int totalAssignments;

        protected int totalAssignmentsChart;

        protected double totalAssignmentsAugment;

        protected int pendingRequests;
        
        protected int pendingDeliveries;

        private List<ChartDataItem> inventoryByType;

        protected double growthAssignment;

        private List<MonthlyData> monthlyAssignments = new List<MonthlyData> { };

        protected IEnumerable<Request> topRequests;

        protected IEnumerable<AssignmentMateriel> AssignmentMateriel;

        protected List<(object AnyData, DateTime Date)> recentActivity = new List<(object AnyData, DateTime Date)> { };

        protected List<MaterialFilterOption> materialTypeOptions = new()
        {
            new("All", "Tous"),
            new("HardWare", "Matériel"),
            new("SoftWare", "Logiciel"),
            new("Mouse", "Souris"),
            new("KeyBoard", "Clavier"),
            new("Laptop", "Portable"),
            new("Mini Pc", "Mini PC"),
            new("Backpack", "Sac à dos"),
            new("Headphone", "Casque"),
            new("Monitor", "Écran"),
            new("Network device", "Équipement réseau"),
            new("Printer", "Imprimante"),
            new("Consumables", "Consommables")
        };
        protected string selectedMaterialType = "All";

        protected List<MaterialFilterOption> materialConditionOptions = new()
        {
            new("Good", "Bon état"),
            new("Repairing", "En réparation"),
            new("Irreparable", "Irréparable")
        };
        protected string selectedMaterialCondition = "Good";

        protected List<Materiel> Materiels;

        protected string userRole;

        /// <summary>Bumps when inventory-by-condition changes so the category chart remounts and CSS animations replay.</summary>
        protected int inventoryCategoryChartAnimKey;
        /// <summary>Bumps when monthly-assignments filters change so the bars remount and replay animation.</summary>
        protected int monthlyAssignmentsChartAnimKey;

        protected IEnumerable<Models.ViewModels.MaterialsListViewModel> materielsList;

        protected double MonthlyAssignmentsAverage => (monthlyAssignments == null || monthlyAssignments.Count == 0)
            ? 0
            : monthlyAssignments.Average(m => m.Count);
        protected MonthlyData? PeakMonth => monthlyAssignments?.OrderByDescending(m => m.Count).FirstOrDefault();
        protected MonthlyData? LowestMonth => monthlyAssignments?.OrderBy(m => m.Count).FirstOrDefault();
        protected string GrowthDirectionLabel => growthAssignment >= 100 ? "Tendance à la hausse" : "Tendance à surveiller";

        protected static string FrCategory(string typeKey) => typeKey switch
        {
            "HardWare" => "Matériel",
            "SoftWare" => "Logiciel",
            "Mouse" => "Souris",
            "KeyBoard" => "Clavier",
            "Laptop" => "Portable",
            "Mini Pc" => "Mini PC",
            "Backpack" => "Sac à dos",
            "Headphone" => "Casque",
            "Monitor" => "Écran",
            "Network device" => "Équipement réseau",
            "Printer" => "Imprimante",
            "Consumables" => "Consommables",
            _ => typeKey
        };

        protected static string StatusFr(string? status) => status switch
        {
            "Urgent" => "Urgent",
            "Normal" => "Normal",
            "Critical" => "Critique",
            "Done" => "Terminé",
            null or "" => "",
            _ => status
        };

        protected override async Task OnInitializedAsync()
        {
            


            AssignmentMateriel = await ITStockManagmentService.GetAssignmentMateriels(new Query { Expand = "Materiel, Assignment" });
            var requests = await ITStockManagmentService.GetRequests(new Query { });

            var offers = await ITStockManagmentService.GetOffers(new Query { });

            Materiels = (await ITStockManagmentService.GetMateriels()).ToList();
            

            var assignments = await ITStockManagmentService.GetAssignments(new Query { Expand = "AssignmentMateriels" });

            var deliveryOrderMaterials = (await ITStockManagmentService.GetDeliveryOrderMateriels(new Query { Expand = "DeliveryOrder, Materiel" }));

            var deliveryOrders = await ITStockManagmentService.GetDeliveryOrders(new Query { Expand = "DeliveryOrderMateriels" });

            topRequests = requests.Where(r => r.Status != "Done").OrderByDescending(r => r.Date).Take(5);

            totalMaterial = Materiels.Sum(m => m.QuantityPDRStock + m.QuantityITStock);

            totalMaterialAugment = deliveryOrderMaterials.Where(m => m.DeliveryOrder.Date < DateTime.Now.AddMonths(-1) && m.DeliveryOrder.Date > DateTime.Now.AddMonths(-2)).Sum(m => m.Qte); //Haw jeek zeda

            if(totalMaterialAugment == 0)
            {
                totalMaterialAugment = 100;
            }
            else
            {
                totalMaterialAugment = ((totalMaterial - totalMaterialAugment) / totalMaterialAugment) * 100;
            }
           

        

            totalAssignments = assignments.Where(assm =>  assm.RestoreDate == null ).Count();

            totalAssignmentsAugment = assignments.Where(assm =>   assm.Date < DateTime.Now.AddMonths(-1) && assm.Date > DateTime.Now.AddMonths(-2)).Count();
            if (totalAssignmentsAugment == 0) {
                totalAssignmentsAugment = 100;
            }
            else
            {
                totalAssignmentsAugment = ((totalAssignments - totalAssignmentsAugment) / totalAssignmentsAugment) * 100;
            }

            pendingRequests = requests.Where(r => r.Status != "Done").Count();

            pendingDeliveries = offers.Where(o => o.Selected == true && o.DeliveryDate.CompareTo(DateTime.Today) > 0).Count();

            //Inventory circle
            inventoryByType = new List<ChartDataItem>
                {
                    new ChartDataItem { Category = FrCategory("HardWare"), Value = Materiels.Where(m => m.Type == "HardWare").Sum(m => m.QuantityPDRStock + m.QuantityITStock) },
                    new ChartDataItem { Category = FrCategory("SoftWare"), Value = Materiels.Where(m => m.Type == "SoftWare").Sum(m => m.QuantityPDRStock + m.QuantityITStock) },
                    new ChartDataItem { Category = FrCategory("Mouse"), Value = Materiels.Where(m => m.Type == "Mouse").Sum(m => m.QuantityPDRStock + m.QuantityITStock) },
                    new ChartDataItem { Category = FrCategory("KeyBoard"), Value = Materiels.Where(m => m.Type == "KeyBoard").Sum(m => m.QuantityPDRStock + m.QuantityITStock) },
                    new ChartDataItem { Category = FrCategory("Laptop"), Value = Materiels.Where(m => m.Type == "Laptop").Sum(m => m.QuantityPDRStock + m.QuantityITStock) },
                    new ChartDataItem { Category = FrCategory("Mini Pc"), Value = Materiels.Where(m => m.Type == "Mini Pc").Sum(m => m.QuantityPDRStock + m.QuantityITStock) },
                    new ChartDataItem { Category = FrCategory("Backpack"), Value = Materiels.Where(m => m.Type == "Backpack").Sum(m => m.QuantityPDRStock + m.QuantityITStock) },
                    new ChartDataItem { Category = FrCategory("Headphone"), Value = Materiels.Where(m => m.Type == "Headphone").Sum(m => m.QuantityPDRStock + m.QuantityITStock) },
                    new ChartDataItem { Category = FrCategory("Monitor"), Value = Materiels.Where(m => m.Type == "Monitor").Sum(m => m.QuantityPDRStock + m.QuantityITStock) },
                    new ChartDataItem { Category = FrCategory("Network device"), Value = Materiels.Where(m => m.Type == "Network device").Sum(m => m.QuantityPDRStock + m.QuantityITStock) },
                    new ChartDataItem { Category = FrCategory("Printer"), Value = Materiels.Where(m => m.Type == "Printer").Sum(m => m.QuantityPDRStock + m.QuantityITStock) },
                    new ChartDataItem { Category = FrCategory("Consumables"), Value = Materiels.Where(m => m.Type == "Consumables").Sum(m => m.QuantityPDRStock + m.QuantityITStock) }


                };

            //Assignment graph
            int currentMonth = DateTime.Today.Month - 5;
            for (int j = 0; j < 5; j++)
            {
                int monthIndex = (currentMonth + j + 12) % 12;
                int actualMonth = monthIndex + 1;
                string monthName = months[monthIndex];
                monthlyAssignments.Add(new MonthlyData
                {
                    Month = monthName,
                    Count = AssignmentMateriel
                        .Where(assm => assm.Assignment.Date.Month == actualMonth &&
                                        assm.Assignment.Date > DateTime.Today.AddMonths(-6) &&
                                     assm.Assignment.OnMission == false &&
                                     assm.Assignment.AssignedTo != 6).Sum(assm => assm.Qte)
                });
            }
            totalAssignmentsChart = monthlyAssignments.Select(massm => massm.Count).Sum();
            int oldAssignemnts = AssignmentMateriel
                        .Where(assm => assm.Assignment.Date < DateTime.Today.AddMonths(-6) &&
                                        assm.Assignment.Date > DateTime.Today.AddMonths(-12) &&
                                      assm.Assignment.OnMission == false &&
                                      assm.Assignment.AssignedTo != 6).Sum(assm => assm.Qte);
                
            if (oldAssignemnts != 0)
            {
                growthAssignment = (monthlyAssignments.Select(massm => massm.Count).Sum() / oldAssignemnts) * 100;
            }
            else
            {
                growthAssignment = 100;
            }


            foreach (var req in requests.Where(request => request.ApprovedAt != null).OrderByDescending(request => request.ApprovedAt).Take(5))
            {
                recentActivity.Add((req, req.ApprovedAt.Value)); 
            }

            foreach (var deliveryOrderMaterial in deliveryOrders.OrderByDescending(delo => delo.Date).Take(5))
            {
                recentActivity.Add((deliveryOrderMaterial, deliveryOrderMaterial.Date));
                
            }
            foreach (var assignment in assignments.OrderByDescending(assm => assm.Date).Take(5))
            {
                recentActivity.Add((assignment, assignment.Date));
            }

            recentActivity = recentActivity.OrderByDescending(rc => rc.Date).Take(5).ToList();

            

            materielsList = Materiels.Where(m => m.QuantityITStock != 0 || m.QuantityPDRStock != 0 )
            .GroupBy(m => m.MaterielName)
                           .Select(g => new Models.ViewModels.MaterialsListViewModel
                           {
                               MatName = g.Key,
                               Qte = g.Sum(m => m.QuantityPDRStock + m.QuantityITStock),
                               Type = g.First().Type
                           }).Where(nm => nm.Qte < 10);

            var authState = await AuthenticationStateProvider.GetAuthenticationStateAsync();
            var claimRole = authState.User?.FindFirst(ClaimTypes.Role)?.Value;
            if (!string.IsNullOrEmpty(claimRole))
            {
                userRole = claimRole;
            }
            else
            {
                var sess = await LocalStorage.GetAsync<UserSession>("UserSession");
                userRole = sess is { Success: true, Value: not null } ? sess.Value.Role : string.Empty;
            }






        }


        protected async Task MaterialConditionsChange()
        {
            if (selectedMaterialCondition == "Good")
            {

                inventoryByType = new List<ChartDataItem>
                {
                    new ChartDataItem { Category = FrCategory("HardWare"), Value = Materiels.Where(m => m.Type == "HardWare").Sum(m => m.QuantityPDRStock + m.QuantityITStock) },
                    new ChartDataItem { Category = FrCategory("SoftWare"), Value = Materiels.Where(m => m.Type == "SoftWare").Sum(m => m.QuantityPDRStock + m.QuantityITStock) },
                    new ChartDataItem { Category = FrCategory("Mouse"), Value = Materiels.Where(m => m.Type == "Mouse").Sum(m => m.QuantityPDRStock + m.QuantityITStock) },
                    new ChartDataItem { Category = FrCategory("KeyBoard"), Value = Materiels.Where(m => m.Type == "KeyBoard").Sum(m => m.QuantityPDRStock + m.QuantityITStock) },
                    new ChartDataItem { Category = FrCategory("Laptop"), Value = Materiels.Where(m => m.Type == "Laptop").Sum(m => m.QuantityPDRStock + m.QuantityITStock) },
                    new ChartDataItem { Category = FrCategory("Mini Pc"), Value = Materiels.Where(m => m.Type == "Mini Pc").Sum(m => m.QuantityPDRStock + m.QuantityITStock) },
                    new ChartDataItem { Category = FrCategory("Backpack"), Value = Materiels.Where(m => m.Type == "Backpack").Sum(m => m.QuantityPDRStock + m.QuantityITStock) },
                    new ChartDataItem { Category = FrCategory("Headphone"), Value = Materiels.Where(m => m.Type == "Headphone").Sum(m => m.QuantityPDRStock + m.QuantityITStock) },
                    new ChartDataItem { Category = FrCategory("Monitor"), Value = Materiels.Where(m => m.Type == "Monitor").Sum(m => m.QuantityPDRStock + m.QuantityITStock) },
                    new ChartDataItem { Category = FrCategory("Network device"), Value = Materiels.Where(m => m.Type == "Network device").Sum(m => m.QuantityPDRStock + m.QuantityITStock) },
                    new ChartDataItem { Category = FrCategory("Printer"), Value = Materiels.Where(m => m.Type == "Printer").Sum(m => m.QuantityPDRStock + m.QuantityITStock) },
                    new ChartDataItem { Category = FrCategory("Consumables"), Value = Materiels.Where(m => m.Type == "Consumables").Sum(m => m.QuantityPDRStock + m.QuantityITStock) }

                };


            }
            else if (selectedMaterialCondition == "Repairing")
            {
               
                inventoryByType = new List<ChartDataItem>
                {
                    new ChartDataItem { Category = FrCategory("HardWare"), Value = Materiels.Where(m => m.Type == "HardWare").Sum(m => m.Repairing_Quantity )},
                    new ChartDataItem { Category = FrCategory("SoftWare"), Value = Materiels.Where(m => m.Type == "SoftWare").Sum(m => m.Repairing_Quantity) },
                    new ChartDataItem { Category = FrCategory("Mouse"), Value = Materiels.Where(m => m.Type == "Mouse").Sum(m => m.Repairing_Quantity) },
                    new ChartDataItem { Category = FrCategory("KeyBoard"), Value = Materiels.Where(m => m.Type == "KeyBoard").Sum(m => m.Repairing_Quantity) },
                    new ChartDataItem { Category = FrCategory("Laptop"), Value = Materiels.Where(m => m.Type == "Laptop").Sum(m => m.Repairing_Quantity) },
                    new ChartDataItem { Category = FrCategory("Mini Pc"), Value = Materiels.Where(m => m.Type == "Mini Pc").Sum(m => m.Repairing_Quantity) },
                    new ChartDataItem { Category = FrCategory("Backpack"), Value = Materiels.Where(m => m.Type == "Backpack").Sum(m => m.Repairing_Quantity) },
                    new ChartDataItem { Category = FrCategory("Headphone"), Value = Materiels.Where(m => m.Type == "Headphone").Sum(m => m.Repairing_Quantity) },
                    new ChartDataItem { Category = FrCategory("Monitor"), Value = Materiels.Where(m => m.Type == "Monitor").Sum(m => m.Repairing_Quantity) },
                    new ChartDataItem { Category = FrCategory("Network device"), Value = Materiels.Where(m => m.Type == "Network device").Sum(m => m.Repairing_Quantity) },
                    new ChartDataItem { Category = FrCategory("Printer"), Value = Materiels.Where(m => m.Type == "Printer").Sum(m => m.Repairing_Quantity) },
                    new ChartDataItem { Category = FrCategory("Consumables"), Value = Materiels.Where(m => m.Type == "Consumables").Sum(m => m.Repairing_Quantity) }

                };
            }
            else 
            {
              
                inventoryByType = new List<ChartDataItem>
                {
                    new ChartDataItem { Category = FrCategory("HardWare"), Value = Materiels.Where(m => m.Type == "HardWare").Sum(m => m.IrreparableQuantity) },
                    new ChartDataItem { Category = FrCategory("SoftWare"), Value = Materiels.Where(m => m.Type == "SoftWare").Sum(m => m.IrreparableQuantity) },
                    new ChartDataItem { Category = FrCategory("Mouse"), Value = Materiels.Where(m => m.Type == "Mouse").Sum(m => m.IrreparableQuantity) },
                    new ChartDataItem { Category = FrCategory("KeyBoard"), Value = Materiels.Where(m => m.Type == "KeyBoard").Sum(m => m.IrreparableQuantity) },
                    new ChartDataItem { Category = FrCategory("Laptop"), Value = Materiels.Where(m => m.Type == "Laptop").Sum(m => m.IrreparableQuantity) },
                    new ChartDataItem { Category = FrCategory("Mini Pc"), Value = Materiels.Where(m => m.Type == "Mini Pc").Sum(m => m.IrreparableQuantity) },
                    new ChartDataItem { Category = FrCategory("Backpack"), Value = Materiels.Where(m => m.Type == "Backpack").Sum(m => m.IrreparableQuantity) },
                    new ChartDataItem { Category = FrCategory("Headphone"), Value = Materiels.Where(m => m.Type == "Headphone").Sum(m => m.IrreparableQuantity) },
                    new ChartDataItem { Category = FrCategory("Monitor"), Value = Materiels.Where(m => m.Type == "Monitor").Sum(m => m.IrreparableQuantity) },
                    new ChartDataItem { Category = FrCategory("Network device"), Value = Materiels.Where(m => m.Type == "Network device").Sum(m => m.IrreparableQuantity) },
                    new ChartDataItem { Category = FrCategory("Printer"), Value = Materiels.Where(m => m.Type == "Printer").Sum(m => m.IrreparableQuantity) },
                    new ChartDataItem { Category = FrCategory("Consumables"), Value = Materiels.Where(m => m.Type == "Consumables").Sum(m => m.IrreparableQuantity) }
                        
                };
            }

            inventoryCategoryChartAnimKey++;
            monthlyAssignmentsChartAnimKey++;
            StateHasChanged();
        }


        protected async Task AssignmentFilter()
        {
            monthlyAssignments.Clear(); 

            if (selectedMaterialType == "All")
            {
                
                int currentMonth = DateTime.Today.Month - 5;
                for (int j = 0; j < 5; j++)
                {
                    int monthIndex = (currentMonth + j + 12) % 12;
                    int actualMonth = monthIndex + 1;
                    string monthName = months[monthIndex];
                    monthlyAssignments.Add(new MonthlyData
                    {
                        Month = monthName,
                        Count = AssignmentMateriel
                            .Where(assm => assm.Assignment.Date.Month == actualMonth &&
                                          assm.Assignment.Date > DateTime.Today.AddMonths(-6) &&
                                         assm.Assignment.OnMission == false &&
                                         assm.Assignment.AssignedTo != 6).Sum(assm => assm.Qte)
                    });
                    totalAssignmentsChart = monthlyAssignments.Select(massm => massm.Count).Sum();
                }

                int oldAssignemnts = AssignmentMateriel
                        .Where(assm => assm.Assignment.Date < DateTime.Today.AddMonths(-6) &&
                                        assm.Assignment.Date > DateTime.Today.AddMonths(-12) &&
                                      assm.Assignment.OnMission == false &&
                                         assm.Assignment.AssignedTo != 6).Sum(assm => assm.Qte);

                if (oldAssignemnts != 0)
                {
                    growthAssignment = (monthlyAssignments.Select(massm => massm.Count).Sum() / oldAssignemnts) * 100;
                }
                else
                {
                    growthAssignment = 100;
                }
            }
            else
            {
                // Filter by material type
                int currentMonth = DateTime.Today.Month - 5;
                for (int j = 0; j < 5; j++)
                {
                    int monthIndex = (currentMonth + j + 12) % 12;
                    int actualMonth = monthIndex + 1;
                    string monthName = months[monthIndex];
                    monthlyAssignments.Add(new MonthlyData
                    {
                        Month = monthName,
                        Count = AssignmentMateriel
                            .Where(assm => assm.Materiel.Type == selectedMaterialType &&
                                         assm.Assignment.Date.Month == actualMonth &&
                                         assm.Assignment.Date > DateTime.Today.AddMonths(-6) &&
                                         assm.Assignment.OnMission == false &&
                                         assm.Assignment.AssignedTo != 6).Sum (assm => assm.Qte)
                    });
                    totalAssignmentsChart = monthlyAssignments.Select(massm => massm.Count).Sum();
                    int oldAssignemnts = AssignmentMateriel
                        .Where(assm => assm.Assignment.Date < DateTime.Today.AddMonths(-6) &&
                                        assm.Assignment.Date > DateTime.Today.AddMonths(-12) &&
                                      assm.Assignment.OnMission == false &&
                                         assm.Assignment.AssignedTo != 6).Sum(assm => assm.Qte);

                    if (oldAssignemnts != 0)
                    {
                        growthAssignment = (monthlyAssignments.Select(massm => massm.Count).Sum() / oldAssignemnts) * 100;
                    }
                    else
                    {
                        growthAssignment = 100;
                    }
                }
            }

            

         
            StateHasChanged();
        }

      

        protected string assignmentText(Assignment assm)
        {

            string materialmessage = "";

            var materialsview = assm.AssignmentMateriels.Select(assmm => new { MatName = assmm.Materiel.MaterielName, Qte = assmm.Qte });

            foreach (var matv in materialsview)
            {
                
                materialmessage = materialmessage + matv.Qte + " " + matv.MatName + ", ";
            }

            return materialmessage.Substring(0, materialmessage.Length - 2);


        }

        protected string deliveryOrderToText (DeliveryOrder deliveryOrder) // will be fixed
        {

            string materialmessage = "";

            var deliveryOrderView = deliveryOrder.DeliveryOrderMateriels.Select(delOrd => new { MatName = delOrd.Materiel.MaterielName, Qte = delOrd.Qte });

            foreach (var delOrd in deliveryOrderView)
            {
                materialmessage = materialmessage + delOrd.Qte + " " + delOrd.MatName + ", ";
            }
           
           
            return materialmessage;

        }

    

        
        private string GetStatusBadgeClass(string status)
        {
            return status switch
            {
                "Urgent" => "badge-warning",
                "Normal" => "badge-success",
                "Critical" => "badge-danger",
                _ => "badge-secondary"
            };
        }

    }

    public sealed record MaterialFilterOption(string Value, string Label);

    public class ChartDataItem
    {
        public string Category { get; set; }
        public double Value { get; set; }
    }

    public class MonthlyData
    {
        public string Month { get; set; }
        public int Count { get; set; }
    }


}