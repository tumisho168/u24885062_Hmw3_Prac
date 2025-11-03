using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using System.Web;

namespace Hmw3.Models
{
    public class SavedReport
    {
        public string FileName { get; set; }
        public string FileType { get; set; }
        public DateTime DateSaved { get; set; }
        public string ReportType { get; set; }
        public string FilePath { get; set; }
        
        public string Description { get; set; }
    }

    public class HomeViewModel
    {
        public List<staffs> StaffList { get; set; }
        public staffs NewStaff { get; set; }  
        public List<customers> CustomerList { get; set; }
        public customers NewCustomer { get; set; } 
        public List<products> ProductList { get; set; }
        public string ProductFilterBrand { get; set; }
        public string ProductFilterCategory { get; set; }
        public int StaffPage { get; set; }
        public int CustomerPage { get; set; }
        public int ProductPage { get; set; }
        public string Base64Pdf { get; set; }
        public string ReportType { get; set; }

        public List<SalesData> SalesFrequency { get; set; } = new List<SalesData>();

        public int? SelectedCustomerId { get; set; }
        
        public List<OrderHistoryData> OrderHistory { get; set; }
        
        public List<SavedReport> SavedReports { get; set; } = new List<SavedReport>();
      
        public List<TopProductData> TopProducts { get; set; }  
        public List<TopCustomerData> TopCustomers { get; set; }   

        public class OrderHistoryData
        {
            public string CustomerName { get; set; }
            public string ProductName { get; set; }
            public DateTime OrderDate { get; set; }
            public int Quantity { get; set; }

        }

        public class TopProductData
        {
            public string Product { get; set; }
            public int Count { get; set; }
        }

        public class TopCustomerData
        {
            public string CustomerName { get; set; }
            public int TotalQuantity { get; set; }
            public List<OrderHistoryData> Orders { get; set; }
        }
       
        public class SalesData
        {
            public string Month { get; set; }
            public int TotalSold { get; set; }
        }
    }

}


