using System;
using System.Collections.Generic;
using System.Linq;
using System.Web;

using System.ComponentModel.DataAnnotations;
namespace Hmw3.Models
{
    using System.ComponentModel.DataAnnotations;

    [MetadataType(typeof(StaffMetadata))]
    public partial class staff
    {
        // leave this empty — it extends your auto-generated model safely
    }

    public class StaffMetadata
    {
        [Required(ErrorMessage = "First name is required.")]
        [StringLength(50, ErrorMessage = "First name cannot exceed 50 characters.")]
        [RegularExpression(@"^[a-zA-Z]+$", ErrorMessage = "First name can contain only letters.")]
        public string first_name { get; set; }

        [Required(ErrorMessage = "Last name is required.")]
        [StringLength(50, ErrorMessage = "Last name cannot exceed 50 characters.")]
        [RegularExpression(@"^[a-zA-Z]+$", ErrorMessage = "Last name can contain only letters.")]
        public string last_name { get; set; }

        [Required(ErrorMessage = "Email is required.")]
        [EmailAddress(ErrorMessage = "Invalid email address.")]
        public string email { get; set; }

        [RegularExpression(@"^\d{10}$", ErrorMessage = "Phone number must be exactly 10 digits.")]
        public string phone { get; set; }

        [Required(ErrorMessage = "Please select a store.")]
        public int store_id { get; set; }

        public int? manager_id { get; set; }
    }

}