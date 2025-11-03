using System;
using System.Collections.Generic;
using System.Linq;
using System.Web;

namespace Hmw3.Models
{
    using System.ComponentModel.DataAnnotations;

    [MetadataType(typeof(CategoryMetadata))]
    public partial class Category
    {
        public string ImagePath { get; set; }
    
  }

    public class CategoryMetadata
    {
        [Display(Name = "Category Name")]
        public string category_name { get; set; }

        [Display(Name = "Category Image")]
        public string ImagePath { get; set; }
    }

}