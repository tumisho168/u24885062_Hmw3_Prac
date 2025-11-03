using Hmw3.Models;
using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Data.Entity;
using System.IO;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using System.Web;
using OfficeOpenXml;
using System.Web.Mvc;
using static Hmw3.Models.HomeViewModel;

namespace Hmw3.Controllers
{
    public class HomeController : Controller
    {

        private BikeStoresEntities db = new BikeStoresEntities();

   
        public ActionResult Index(int staffPage = 1,int customerPage = 1,int productPage = 1,string ProductFilterBrand = "",string ProductFilterCategory = "")
        {
            var model = new HomeViewModel();
            
            db.Configuration.ProxyCreationEnabled = false;

            var staffList = db.staffs
                            .Include(s => s.stores)
                            .Include(s => s.staffs2)
                            .Include(s => s.orders.Select(o => o.order_items.Select(oi => oi.products)))
                            .OrderBy(s => s.staff_id)
                            .ToList();


            model.StaffList = staffList;
            model.StaffPage = staffPage;

            var customerList = db.customers
                                 .OrderBy(c => c.customer_id)
                                 .ToList();
            model.CustomerList = customerList;
            model.CustomerPage = customerPage;

            var products = db.products
                             .Include(p => p.brands)      
                             .Include(p => p.categories)  
                             .AsQueryable();
           
            if (!string.IsNullOrEmpty(ProductFilterBrand))
                products = products.Where(p => p.brands.brand_name == ProductFilterBrand);

            if (!string.IsNullOrEmpty(ProductFilterCategory))
                products = products.Where(p => p.categories.category_name == ProductFilterCategory);

            model.ProductList = products.OrderBy(p => p.product_id).ToList();
            model.ProductPage = productPage;

            model.ProductFilterBrand = ProductFilterBrand;
            model.ProductFilterCategory = ProductFilterCategory;

            ViewBag.StoreList = db.stores.ToList();
            ViewBag.ManagerList = db.staffs.ToList();




            return View(model);
        }

        public async Task<ActionResult> Maintain(int staffPage = 1,int customerPage = 1,int productPage = 1,string ProductFilterBrand = "",string ProductFilterCategory = "")
        {
            var model = new HomeViewModel();
            db.Configuration.ProxyCreationEnabled = false;

            var staffList = await db.staffs
                .Include(s => s.stores)
                .Include(s => s.staffs2)
                .Include(s => s.orders.Select(o => o.order_items.Select(oi => oi.products)))
                .OrderBy(s => s.staff_id)
                .ToListAsync();


            var customerList = await db.customers
                .OrderBy(c => c.customer_id)
                .ToListAsync();

            var products = db.products
                .Include(p => p.brands)
                .Include(p => p.categories)
                .AsQueryable();

            if (!string.IsNullOrEmpty(ProductFilterBrand))
                products = products.Where(p => p.brands.brand_name == ProductFilterBrand);

            if (!string.IsNullOrEmpty(ProductFilterCategory))
                products = products.Where(p => p.categories.category_name == ProductFilterCategory);

            model.StaffList = staffList;
            model.CustomerList = customerList;
            model.ProductList = await products.OrderBy(p => p.product_id).ToListAsync();

            model.StaffPage = staffPage;
            model.CustomerPage = customerPage;
            model.ProductPage = productPage;
            model.ProductFilterBrand = ProductFilterBrand;
            model.ProductFilterCategory = ProductFilterCategory;

            ViewBag.StoreList = await db.stores.ToListAsync();
            ViewBag.ManagerList = await db.staffs.ToListAsync();

            return View(model);
        }

        public async Task<ActionResult> Reports(int? customerId)
        {
            db.Configuration.ProxyCreationEnabled = false;

            var model = new HomeViewModel();
            model.CustomerList = await db.customers.OrderBy(c => c.first_name).ToListAsync();

            var ordersQuery = db.orders
            .Include(o => o.customers)
            .Include(o => o.order_items.Select(oi => oi.products));

            if (customerId.HasValue)
            {
                ordersQuery = ordersQuery.Where(o => o.customers.customer_id == customerId.Value);
                model.SelectedCustomerId = customerId.Value;
            }

            var orders = await ordersQuery.ToListAsync();



            var salesByMonth = orders
                .SelectMany(o => o.order_items, (o, oi) => new { oi, o.order_date })
                .GroupBy(x => new { x.order_date.Year, x.order_date.Month })
                .Select(g => new SalesData
                {
                    Month = g.Key.Month + "/" + g.Key.Year,
                    TotalSold = g.Sum(x => x.oi.quantity)
                })
                .OrderBy(x => x.Month)

                .ToList();
            model.SalesFrequency = salesByMonth;


            // Load order history
            var orderHistory = await db.order_items
                .Include(oi => oi.orders)
                .Include(oi => oi.orders.customers)
                .Include(oi => oi.products)
                .Where(oi => !customerId.HasValue || oi.orders.customer_id == customerId.Value)
                .Select(oi => new OrderHistoryData
                {
                    CustomerName = oi.orders.customers.first_name + " " + oi.orders.customers.last_name,
                    ProductName = oi.products.product_name,
                    OrderDate = oi.orders.order_date,
                    Quantity = oi.quantity
                })
                .OrderBy(o => o.CustomerName)
                .ThenByDescending(o => o.OrderDate)
                .ToListAsync();

            model.OrderHistory = orderHistory;

            // Top 5 products
            model.TopProducts = orderHistory
                .GroupBy(o => o.ProductName)
                .Select(g => new TopProductData
                {
                    Product = g.Key,
                    Count = g.Count()
                })
                .OrderByDescending(x => x.Count)
                .Take(5)
                .ToList();

            // Top 10 customers by quantity
            model.TopCustomers = orderHistory
                .GroupBy(o => o.CustomerName)
                .Select(g => new TopCustomerData
                {
                    CustomerName = g.Key,
                    TotalQuantity = g.Sum(o => o.Quantity),
                    Orders = g.ToList()
                })
                .OrderByDescending(x => x.TotalQuantity)
                .Take(10)
                .ToList();

            var savedReports = Session["SavedReports"] as List<SavedReport>;
            if (savedReports != null)
            {
                model.SavedReports = savedReports;
            }

            Session["TopCustomers"] = model.TopCustomers;

            return View("Reports", model);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public ActionResult CreateStaff([Bind(Include = "first_name,last_name,email,phone,active,store_id,manager_id")] staffs newStaff)
        {
            if (db.staffs.Any(s => s.email == newStaff.email))
            {
                TempData["ErrorMessage"] = "A staff member with this email already exists.";
                return RedirectToAction("Index");
            }

            if (ModelState.IsValid)
            {
                db.staffs.Add(newStaff);
                db.SaveChanges();
                TempData["SuccessMessage"] = "Staff member created successfully!";
                return RedirectToAction("Index");
            }

            TempData["ErrorMessage"] = "Failed to create staff member. Please check your input.";
            ViewBag.StoreList = db.stores.ToList();
            ViewBag.ManagerList = db.staffs.ToList();
            return View(newStaff);
        }


        [HttpPost]
        [ValidateAntiForgeryToken]
        public ActionResult CreateCustomer(customers newCustomer)
        {
            if (string.IsNullOrWhiteSpace(newCustomer.first_name) ||
                string.IsNullOrWhiteSpace(newCustomer.last_name) ||
                string.IsNullOrWhiteSpace(newCustomer.email))
            {
                TempData["ErrorMessage"] = "Please fill in all required fields!";
                return RedirectToAction("Index");
            }

            db.customers.Add(newCustomer);
            db.SaveChanges();
            TempData["SuccessMessage"] = "Customer created successfully!";
            return RedirectToAction("Index");
        }


        // edit staff 
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<ActionResult> EditFromMaintain([Bind(Include = "staff_id,first_name,last_name,email,phone,active,store_id,manager_id")] staffs staff)
        {
            if (ModelState.IsValid)
            {
                db.Entry(staff).State = EntityState.Modified;
                await db.SaveChangesAsync();

                TempData["StaffMessage"] = "Staff updated successfully!";
                return RedirectToAction("Maintain", "Home");
            }

            TempData["StaffMessage"] = "Failed to update staff.";
            return RedirectToAction("Maintain", "Home");
        }

        // delete staff 
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<ActionResult> DeleteFromMaintain(int id)
        {
            var staff = await db.staffs.FindAsync(id);
            if (staff == null)
            {
                TempData["StaffMessage"] = "Staff not found.";
                return RedirectToAction("Maintain", "Home");
            }

            try
            {
                db.staffs.Remove(staff);
                await db.SaveChangesAsync();
                TempData["StaffMessage"] = "Staff deleted successfully!";
            }
            catch (System.Data.Entity.Infrastructure.DbUpdateException ex)
            {
                
                TempData["StaffMessage"] = "Cannot delete this staff member because they manage other employees.";
            }

            return RedirectToAction("Maintain", "Home");
        }

        // Edit customer 
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<ActionResult> EditCustomerFromMaintain([Bind(Include = "customer_id,first_name,last_name,email,phone,city,state,zip_code")] customers customer)
        {
            if (ModelState.IsValid)
            {
                db.Entry(customer).State = EntityState.Modified;
                await db.SaveChangesAsync();
                TempData["CustomerMessage"] = "Customer updated successfully!";
                return RedirectToAction("Maintain", "Home");
            }
            TempData["CustomerMessage"] = "Failed to update customer.";
            return RedirectToAction("Maintain", "Home");
        }

        //delete customer 
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<ActionResult> DeleteCustomerFromMaintain(int id)
        {
            var customer = await db.customers.FindAsync(id);
            if (customer != null)
            {
                db.customers.Remove(customer);
                await db.SaveChangesAsync();
                TempData["CustomerMessage"] = "Customer deleted successfully!";
            }
            else
            {
                TempData["CustomerMessage"] = "Failed to delete customer.";
            }

            return RedirectToAction("Maintain", "Home");
        }

        //Edit product 
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<ActionResult> EditProductFromMaintain([Bind(Include = "product_id,product_name,list_price,model_year,brand_id,category_id")] products product)
        {
            if (ModelState.IsValid)
            {
                if (product.model_year < 1900 || product.model_year > DateTime.Now.Year + 1)
                {
                    TempData["ProductMessage"] = "Invalid model year.";
                    return RedirectToAction("Maintain", "Home");
                }

                if (product.list_price <= 0)
                {
                    TempData["ProductMessage"] = "Price must be greater than zero.";
                    return RedirectToAction("Maintain", "Home");
                }


                db.Entry(product).State = EntityState.Modified;
                await db.SaveChangesAsync();

                TempData["ProductMessage"] = "Product updated successfully!";
                return RedirectToAction("Maintain", "Home");
            }

            TempData["ProductMessage"] = "Failed to update product.";
            return RedirectToAction("Maintain", "Home");
        }

        //delete product 
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<ActionResult> DeleteProductFromMaintain(int id)
        {
            var product = await db.products.FindAsync(id);
            if (product != null)
            {
                db.products.Remove(product);
                await db.SaveChangesAsync();
                TempData["ProductDeleteMessage"] = "Product deleted successfully!";
            }
            else
            {
                TempData["ProductDeleteMessage"] = "Failed to delete product.";
            }

            return RedirectToAction("Maintain", "Home");
        }

        [HttpPost]
        [ValidateInput(false)]
        public ActionResult SaveReport(string fileName, string fileType, string ReportType, string Description, string Base64Data = null )
        {
            if (string.IsNullOrEmpty(fileName) || string.IsNullOrEmpty(fileType))
            {
                TempData["Message"] = "File name or type is missing!";
                return RedirectToAction("Reports");
            }
            string folderPath = Server.MapPath("~/Reports");
            if (!Directory.Exists(folderPath))
                Directory.CreateDirectory(folderPath);

            string safeFileName = Path.GetFileNameWithoutExtension(fileName);
            string fullPath = Path.Combine(folderPath, safeFileName + "." + fileType.ToLower());

            try
            {
                if (fileType.ToLower() == "pdf")
                {
                    if (string.IsNullOrEmpty(Base64Data))
                    {
                        TempData["Message"] = "PDF data missing!";
                        return RedirectToAction("Reports");
                    }

                    byte[] pdfBytes = Convert.FromBase64String(Base64Data);
                    System.IO.File.WriteAllBytes(fullPath, pdfBytes);
                }
                else
                { 
                    if (ReportType == "SalesFrequency")
                    {
                        var salesData = Session["SalesFrequencyData"] as List<SalesData>;
                        if (salesData == null || !salesData.Any())
                        {
                            TempData["Message"] = "No sales frequency data to export!";
                            return RedirectToAction("Reports");
                        }
                        if (fileType.ToLower() == "csv")
                        {
                            var csvContent = new StringBuilder();
                            csvContent.AppendLine("Month,Total Sold");

                            foreach (var item in salesData)
                            {
                                csvContent.AppendLine($"{item.Month},{item.TotalSold}");
                            }

                            System.IO.File.WriteAllText(fullPath, csvContent.ToString());
                        }
                        else if (fileType.ToLower() == "xlsx")
                        {
                            OfficeOpenXml.ExcelPackage.LicenseContext = OfficeOpenXml.LicenseContext.NonCommercial;
                            using (var package = new ExcelPackage())
                            {
                                var ws = package.Workbook.Worksheets.Add("Sales Frequency");
                                ws.Cells[1, 1].Value = "Month";
                                ws.Cells[1, 2].Value = "Total Sold";

                                int row = 2;
                                foreach (var item in salesData)
                                {
                                    ws.Cells[row, 1].Value = item.Month;
                                    ws.Cells[row, 2].Value = item.TotalSold;
                                    row++;
                                }

                                package.SaveAs(new FileInfo(fullPath));
                            }
                        }
                    }
                    else if (ReportType == "OrderHistory")
                    {
                        var topCustomers = Session["TopCustomers"] as List<HomeViewModel.TopCustomerData>;
                        if (topCustomers == null || !topCustomers.Any())
                        {
                            TempData["Message"] = "No Order History data to export!";
                            return RedirectToAction("Reports");
                        }

                        if (fileType.ToLower() == "csv")
                        {
                            var csv = new StringBuilder();
                            csv.AppendLine("Customer,Product,Order Date,Quantity");
                            foreach (var customer in topCustomers)
                            {
                                if (customer.Orders == null) continue;
                                foreach (var order in customer.Orders)
                                    csv.AppendLine($"{customer.CustomerName},{order.ProductName},{order.OrderDate:yyyy-MM-dd},{order.Quantity}");
                            }
                            System.IO.File.WriteAllText(fullPath, csv.ToString());
                        }
                        else if (fileType.ToLower() == "xlsx")
                        {
                            OfficeOpenXml.ExcelPackage.LicenseContext = OfficeOpenXml.LicenseContext.NonCommercial;
                            using (var package = new ExcelPackage())
                            {
                                var ws = package.Workbook.Worksheets.Add("OrderHistory");
                                ws.Cells[1, 1].Value = "Customer";
                                ws.Cells[1, 2].Value = "Product";
                                ws.Cells[1, 3].Value = "Order Date";
                                ws.Cells[1, 4].Value = "Quantity";

                                int row = 2;
                                foreach (var customer in topCustomers)
                                {
                                    if (customer.Orders == null) continue;
                                    foreach (var order in customer.Orders)
                                    {
                                        ws.Cells[row, 1].Value = customer.CustomerName;
                                        ws.Cells[row, 2].Value = order.ProductName;
                                        ws.Cells[row, 3].Value = order.OrderDate.ToString("yyyy-MM-dd");
                                        ws.Cells[row, 4].Value = order.Quantity;
                                        row++;
                                    }
                                }
                                package.SaveAs(new FileInfo(fullPath));
                            }
                        }
                    }
                    else
                    {
                        TempData["Message"] = "Unsupported report type!";
                        return RedirectToAction("Reports");
                    }
                }
                var savedReports = Session["SavedReports"] as List<SavedReport> ?? new List<SavedReport>();
                savedReports.Add(new SavedReport
                {
                    FileName = Path.GetFileName(fullPath),
                    FileType = fileType,
                    DateSaved = DateTime.Now,
                    ReportType = ReportType,
                    Description = Description,
                    FilePath = Url.Content("~/Reports/" + Path.GetFileName(fullPath))
                });
                Session["SavedReports"] = savedReports;

                TempData["Message"] = $"Report '{safeFileName}.{fileType}' saved successfully!";
            }
            catch (Exception ex)
            {
                TempData["Message"] = "Error saving report: " + ex.Message;
            }

            return RedirectToAction("Reports");
        }


        [HttpPost]
        public ActionResult DeleteReport(string fileName)
        {
            if (!string.IsNullOrEmpty(fileName))
            {
                string fullPath = Path.Combine(Server.MapPath("~/Reports"), fileName);
                if (System.IO.File.Exists(fullPath))
                    System.IO.File.Delete(fullPath);

                
                var savedReports = Session["SavedReports"] as List<SavedReport>;
                if (savedReports != null)
                {
                    var reportToRemove = savedReports.FirstOrDefault(r => r.FileName == fileName);
                    if (reportToRemove != null)
                        savedReports.Remove(reportToRemove);

                    Session["SavedReports"] = savedReports;
                }

                TempData["Message"] = $"Report '{fileName}' deleted successfully!";
            }

            return RedirectToAction("Reports");
        }


        [HttpGet]
        public ActionResult DownloadReport(string fileName)
        {
            if (string.IsNullOrEmpty(fileName))
                return RedirectToAction("Reports");

            string fullPath = Path.Combine(Server.MapPath("~/Reports"), fileName);
            if (!System.IO.File.Exists(fullPath))
                return RedirectToAction("Reports");

            string contentType;
            switch (Path.GetExtension(fileName).ToLower())
            {
                case ".pdf":
                    contentType = "application/pdf";
                    break;
                case ".csv":
                    contentType = "text/csv";
                    break;
                case ".xlsx":
                    contentType = "application/vnd.openxmlformats-officedocument.spreadsheetml.sheet";
                    break;
                default:
                    contentType = "application/octet-stream";
                    break;
            }

            return File(fullPath, contentType, fileName);
        }

    }
}