namespace FileUploadApp.Models
{
	public class FileInfo
	{
		public string FileName { get; set; } = string.Empty;
		public string ContentType { get; set; } = string.Empty;
		public long Size { get; set; }
		public string Content { get; set; } = string.Empty;
		public bool IsImage { get; set; }
		public bool IsPdf { get; set; }
		public bool IsText { get; set; }
		public string Base64Content { get; set; } = string.Empty;
	}
}