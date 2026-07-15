using System.Collections.Generic;

namespace Web.Models
{
    public class HomeViewModel
    {
        public List<Product> Products { get; set; }

        public List<Category> Categories { get; set; }
    }
}