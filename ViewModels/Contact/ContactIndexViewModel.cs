using Microsoft.AspNetCore.Mvc.ModelBinding;
using Microsoft.AspNetCore.Mvc.ModelBinding.Validation;

namespace KolevMetal.ViewModels.Contact
{
    public class ContactIndexViewModel
    {
        [BindNever]
        [ValidateNever]
        public CompanyContactViewModel Company { get; set; }
            = new();

        public ContactFormViewModel Form { get; set; }
            = new();
    }
}