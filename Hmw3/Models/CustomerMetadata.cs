using System;
using System.Collections.Generic;
using System.Linq;
using System.Web;
using System.ComponentModel.DataAnnotations;

namespace Hmw3.Models
{
    [MetadataType(typeof(CustomerMetadata))]
    public partial class customer
    {
        // Extends your scaffolded EF model safely
    }

    public class CustomerMetadata
    {
        [Required(ErrorMessage = "First name is required.")]
        [StringLength(50, ErrorMessage = "First name cannot exceed 50 characters.")]
        [RegularExpression(@"^[a-zA-Z]+$", ErrorMessage = "First name can contain only letters.")]
        public string first_name { get; set; }

        [Required(ErrorMessage = "Last name is required.")]
        [StringLength(50, ErrorMessage = "Last name cannot exceed 50 characters.")]
        [RegularExpression(@"^[a-zA-Z]+$", ErrorMessage = "Last name can contain only letters.")]
        public string last_name { get; set; }

        [EmailAddress(ErrorMessage = "Invalid email address.")]
        public string email { get; set; }

        [RegularExpression(@"^\d{10}$", ErrorMessage = "Phone number must be exactly 10 digits.")]
        public string phone { get; set; }

        [StringLength(100, ErrorMessage = "Street cannot exceed 255 characters.")]
        public string street { get; set; }

        [StringLength(50, ErrorMessage = "City cannot exceed 50 characters.")]
        public string city { get; set; }

        [StringLength(50, ErrorMessage = "State cannot exceed 50 characters.")]
        public string state { get; set; }

        [RegularExpression(@"^\d{5}$", ErrorMessage = "Zip code must be exactly 5 digits.")]
        public string zip_code { get; set; }
    }
}