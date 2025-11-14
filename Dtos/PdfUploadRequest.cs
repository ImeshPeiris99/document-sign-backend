// Dtos/PdfUploadRequest.cs
namespace DocumentSignAPI.Dtos
{
    public class PdfUploadRequest
    {
        // base64 string WITHOUT the "data:..." prefix
        public string FileData { get; set; }

        // example: signed-document-B6D25CB2-....pdf
        public string FileName { get; set; }
    }
}
  