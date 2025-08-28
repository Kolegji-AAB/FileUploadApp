using Microsoft.AspNetCore.Mvc;
using FileUploadApp.Models;
using System.Text;

namespace FileUploadApp.Controllers
{
	public class FileUploadController : Controller
	{
		private readonly IWebHostEnvironment _environment;
		private readonly string _uploadsPath;
		private const int MaxFileSize = 50 * 1024 * 1024; // 50MB

		[HttpGet]
		public IActionResult Test()
		{
			return View();
		}
		public FileUploadController(IWebHostEnvironment environment)
		{
			_environment = environment;
			_uploadsPath = Path.Combine(_environment.WebRootPath, "uploads");

			// Ensure uploads directory exists
			if (!Directory.Exists(_uploadsPath))
			{
				Directory.CreateDirectory(_uploadsPath);
			}
		}

		[HttpGet]
		public IActionResult Index()
		{
			return View(new FileUploadRequest());
		}
		[HttpGet]
		public IActionResult ViewPdf(string fileName)
		{
			if (string.IsNullOrEmpty(fileName))
			{
				return BadRequest("File name is required");
			}

			var filePath = Path.Combine(_uploadsPath, fileName);

			if (!System.IO.File.Exists(filePath))
			{
				return NotFound("File not found");
			}

			var fileBytes = System.IO.File.ReadAllBytes(filePath);

			// Return PDF with proper headers for inline viewing
			Response.Headers.Add("Content-Disposition", $"inline; filename=\"{Path.GetFileName(fileName)}\"");
			return File(fileBytes, "application/pdf");
		}
		[HttpPost]
		public async Task<IActionResult> Upload(FileUploadRequest request)
		{
			if (!ModelState.IsValid)
			{
				return View("Index", request);
			}

			var uploadedFiles = new List<(string OriginalName, string StoredName, string ContentType)>();

			if (request.Files != null && request.Files.Any())
			{
				foreach (var file in request.Files)
				{
					if (file.Length > 0)
					{
						if (file.Length > MaxFileSize)
						{
							ModelState.AddModelError("Files", $"File {file.FileName} is too large. Maximum size is 50MB.");
							return View("Index", request);
						}

						var fileName = Path.GetFileName(file.FileName);
						var uniqueFileName = $"{Guid.NewGuid()}_{fileName}";
						var filePath = Path.Combine(_uploadsPath, uniqueFileName);

						using (var stream = new FileStream(filePath, FileMode.Create))
						{
							await file.CopyToAsync(stream);
						}

						uploadedFiles.Add((fileName, uniqueFileName, file.ContentType));
					}
				}
			}

			ViewBag.Message = $"Successfully uploaded {uploadedFiles.Count} files for request: {request.Name}";
			ViewBag.UploadedFiles = uploadedFiles;
			ViewBag.RequestName = request.Name;
			ViewBag.RequestDescription = request.Description;

			return View("Success");
		}
		[HttpPost]
		public async Task<IActionResult> PreviewFile(IFormFile file)
		{
			if (file == null || file.Length == 0)
			{
				return Json(new { success = false, message = "No file selected" });
			}

			try
			{
				var fileInfo = new
				{
					fileName = file.FileName,
					contentType = file.ContentType,
					size = file.Length,
					sizeFormatted = FormatFileSize(file.Length),
					isImage = IsImageFile(file.ContentType, file.FileName),
					isPdf = IsPdfFile(file.ContentType, file.FileName),
					isText = IsTextFile(file.ContentType, file.FileName),
					content = "",
					base64Content = "",
					fileIcon = GetFileIcon(file.ContentType, file.FileName)
				};

				using (var memoryStream = new MemoryStream())
				{
					await file.CopyToAsync(memoryStream);
					var fileBytes = memoryStream.ToArray();

					// Process content based on file type
					if (fileInfo.isImage)
					{
						return Json(new
						{
							success = true,
							fileInfo = new
							{
								fileName = fileInfo.fileName,
								contentType = fileInfo.contentType,
								size = fileInfo.size,
								sizeFormatted = fileInfo.sizeFormatted,
								isImage = true,
								isPdf = false,
								isText = false,
								content = "",
								base64Content = Convert.ToBase64String(fileBytes),
								fileIcon = fileInfo.fileIcon
							}
						});
					}
					else if (fileInfo.isPdf)
					{
						return Json(new
						{
							success = true,
							fileInfo = new
							{
								fileName = fileInfo.fileName,
								contentType = fileInfo.contentType,
								size = fileInfo.size,
								sizeFormatted = fileInfo.sizeFormatted,
								isImage = false,
								isPdf = true,
								isText = false,
								content = "",
								base64Content = Convert.ToBase64String(fileBytes),
								fileIcon = fileInfo.fileIcon
							}
						});
					}
					else if (fileInfo.isText && fileBytes.Length <= 1024 * 1024) // Only preview text files up to 1MB
					{
						var textContent = System.Text.Encoding.UTF8.GetString(fileBytes);
						// Limit preview to first 500 characters
						if (textContent.Length > 500)
						{
							textContent = textContent.Substring(0, 500) + "...";
						}

						return Json(new
						{
							success = true,
							fileInfo = new
							{
								fileName = fileInfo.fileName,
								contentType = fileInfo.contentType,
								size = fileInfo.size,
								sizeFormatted = fileInfo.sizeFormatted,
								isImage = false,
								isPdf = false,
								isText = true,
								content = textContent,
								base64Content = "",
								fileIcon = fileInfo.fileIcon
							}
						});
					}
					else
					{
						return Json(new
						{
							success = true,
							fileInfo = new
							{
								fileName = fileInfo.fileName,
								contentType = fileInfo.contentType,
								size = fileInfo.size,
								sizeFormatted = fileInfo.sizeFormatted,
								isImage = false,
								isPdf = false,
								isText = false,
								content = "Binary file - cannot preview content",
								base64Content = "",
								fileIcon = fileInfo.fileIcon
							}
						});
					}
				}
			}
			catch (Exception ex)
			{
				return Json(new { success = false, message = $"Error reading file: {ex.Message}" });
			}
		}

		// Helper methods - add these to your controller
		private string FormatFileSize(long bytes)
		{
			if (bytes == 0) return "0 Bytes";
			string[] suffixes = { "Bytes", "KB", "MB", "GB", "TB" };
			int counter = 0;
			decimal number = (decimal)bytes;
			while (Math.Round(number / 1024) >= 1)
			{
				number = number / 1024;
				counter++;
			}
			return string.Format("{0:n1} {1}", number, suffixes[counter]);
		}

		private string GetFileIcon(string contentType, string fileName)
		{
			if (IsImageFile(contentType, fileName)) return "fa-file-image";
			if (IsPdfFile(contentType, fileName)) return "fa-file-pdf";
			if (IsTextFile(contentType, fileName)) return "fa-file-text";
			return "fa-file";
		}

		[HttpGet]
		public IActionResult ViewFile(string fileName)
		{
			if (string.IsNullOrEmpty(fileName))
			{
				return BadRequest("File name is required");
			}

			var filePath = Path.Combine(_uploadsPath, fileName);

			if (!System.IO.File.Exists(filePath))
			{
				return NotFound("File not found");
			}

			var contentType = GetContentType(fileName);
			var fileBytes = System.IO.File.ReadAllBytes(filePath);

			// For PDF files, set proper headers to display in browser
			if (contentType == "application/pdf")
			{
				Response.Headers.Add("Content-Disposition", $"inline; filename=\"{Path.GetFileName(fileName)}\"");
			}

			return File(fileBytes, contentType);
		}

		[HttpGet]
		public IActionResult DownloadFile(string fileName)
		{
			if (string.IsNullOrEmpty(fileName))
			{
				return BadRequest("File name is required");
			}

			var filePath = Path.Combine(_uploadsPath, fileName);

			if (!System.IO.File.Exists(filePath))
			{
				return NotFound("File not found");
			}

			var contentType = GetContentType(fileName);
			var fileBytes = System.IO.File.ReadAllBytes(filePath);
			var originalFileName = fileName.Substring(37); // Remove GUID prefix

			return File(fileBytes, contentType, originalFileName);
		}

		private bool IsImageFile(string contentType, string fileName)
		{
			var imageTypes = new[] { "image/jpeg", "image/jpg", "image/png", "image/gif", "image/bmp", "image/webp" };
			var imageExtensions = new[] { ".jpg", ".jpeg", ".png", ".gif", ".bmp", ".webp" };

			return imageTypes.Contains(contentType.ToLowerInvariant()) ||
				   imageExtensions.Contains(Path.GetExtension(fileName).ToLowerInvariant());
		}

		private bool IsPdfFile(string contentType, string fileName)
		{
			return contentType.Equals("application/pdf", StringComparison.OrdinalIgnoreCase) ||
				   Path.GetExtension(fileName).Equals(".pdf", StringComparison.OrdinalIgnoreCase);
		}

		private bool IsTextFile(string contentType, string fileName)
		{
			var textTypes = new[] { "text/plain", "text/html", "text/css", "text/javascript",
								   "application/json", "application/xml", "text/xml",
								   "application/javascript", "text/csv" };
			var textExtensions = new[] { ".txt", ".html", ".htm", ".css", ".js", ".json",
										".xml", ".csv", ".md", ".log", ".config" };

			return textTypes.Contains(contentType.ToLowerInvariant()) ||
				   textExtensions.Contains(Path.GetExtension(fileName).ToLowerInvariant());
		}

		private string GetContentType(string fileName)
		{
			var extension = Path.GetExtension(fileName).ToLowerInvariant();
			return extension switch
			{
				".pdf" => "application/pdf",
				".jpg" or ".jpeg" => "image/jpeg",
				".png" => "image/png",
				".gif" => "image/gif",
				".bmp" => "image/bmp",
				".webp" => "image/webp",
				".txt" => "text/plain",
				".html" or ".htm" => "text/html",
				".css" => "text/css",
				".js" => "application/javascript",
				".json" => "application/json",
				".xml" => "application/xml",
				".csv" => "text/csv",
				".md" => "text/markdown",
				".log" => "text/plain",
				_ => "application/octet-stream"
			};
		}
	}
}