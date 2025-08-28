namespace FileUploadApp.Models
{
	public class FilePreviewInfo
	{
		public string FileName { get; set; } = string.Empty;
		public string ContentType { get; set; } = string.Empty;
		public long Size { get; set; }
		public string SizeFormatted => FormatFileSize(Size);
		public string Content { get; set; } = string.Empty;
		public bool IsImage { get; set; }
		public bool IsPdf { get; set; }
		public bool IsText { get; set; }
		public string Base64Content { get; set; } = string.Empty;
		public string FileIcon => GetFileIcon();

		private string FormatFileSize(long bytes)
		{
			string[] suffixes = { "B", "KB", "MB", "GB" };
			int counter = 0;
			decimal number = bytes;
			while (Math.Round(number / 1024) >= 1)
			{
				number /= 1024;
				counter++;
			}
			return $"{number:n1} {suffixes[counter]}";
		}

		private string GetFileIcon()
		{
			if (IsImage) return "fa-file-image";
			if (IsPdf) return "fa-file-pdf";
			if (IsText) return "fa-file-text";
			return "fa-file";
		}
	}
}