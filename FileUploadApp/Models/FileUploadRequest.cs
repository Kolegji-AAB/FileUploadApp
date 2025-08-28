using System.ComponentModel.DataAnnotations;

namespace FileUploadApp.Models
{
	public class FileUploadRequest
	{
		[Required(ErrorMessage = "Name is required")]
		[Display(Name = "Name")]
		public string Name { get; set; } = string.Empty;

		[Required(ErrorMessage = "Description is required")]
		[Display(Name = "Description")]
		public string Description { get; set; } = string.Empty;

		[Display(Name = "Files")]
		public List<IFormFile> Files { get; set; } = new List<IFormFile>();
	}
}