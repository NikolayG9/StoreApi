using Microsoft.AspNetCore.Http;

namespace Store.Application.DataTransferObjects
{
    public class ImageFileDto
    {
        public int Id { get; set; }
        public string? AltText { get; set; }
        public string? ImageUrl { get; set; }
        public bool IsMain { get; set; }
        public bool IsNew { get; set; }
        public bool IsChanged { get; set; }
        public bool IsDeleted { get; set; }
        public IFormFile? File { get; set; }
    }
}
