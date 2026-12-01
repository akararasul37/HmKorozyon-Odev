using System.Collections.Generic;
using System.Text.Json;

namespace HmKorozyon.Models
{
    public class CertificateItem
    {
        public string Id { get; set; } = string.Empty;
        public string Title { get; set; } = string.Empty;
        public string Title_EN { get; set; } = string.Empty;
        public string Description { get; set; } = string.Empty;
        public string Description_EN { get; set; } = string.Empty;
        public string FilePath { get; set; } = string.Empty;
        public int OrderIndex { get; set; } = 0;
    }

    public class AboutDocumentsData
    {
        private const string DefaultPresentationPdf = "/pdf/HM_CORROSION_COMPANY_PRESENTATION.pdf";
        private const string DefaultCatalogPdf = "/pdf/hm_catalog_ing.pdf";

        public string CompanyPresentationPdf { get; set; } = DefaultPresentationPdf;
        public string CatalogPdf { get; set; } = DefaultCatalogPdf;
        public string QualityPdf { get; set; } = "";
        public string? CompanyPresentationPdfTr { get; set; }
        public string? CompanyPresentationPdfEn { get; set; }
        public string? CatalogPdfTr { get; set; }
        public string? CatalogPdfEn { get; set; }
        public string? QualityPdfTr { get; set; }
        public string? QualityPdfEn { get; set; }
        public List<CertificateItem> QualityCertificates { get; set; } = new List<CertificateItem>();

        public (string Tr, string En, bool SharedTr, bool SharedEn) GetPdfPaths(string documentType)
        {
            var (shared, tr, en, defaultPath) = documentType switch
            {
                "presentation" => (CompanyPresentationPdf, CompanyPresentationPdfTr, CompanyPresentationPdfEn, DefaultPresentationPdf),
                "catalog" => (CatalogPdf, CatalogPdfTr, CatalogPdfEn, DefaultCatalogPdf),
                "quality" => (QualityPdf, QualityPdfTr, QualityPdfEn, ""),
                _ => throw new ArgumentOutOfRangeException(nameof(documentType))
            };

            var fallback = string.IsNullOrWhiteSpace(shared) ? defaultPath : shared;
            var useSharedTr = string.IsNullOrWhiteSpace(tr);
            var useSharedEn = string.IsNullOrWhiteSpace(en);
            return (useSharedTr ? fallback : tr!, useSharedEn ? fallback : en!, useSharedTr, useSharedEn);
        }

        public static AboutDocumentsData Load(string webRootPath, bool allowFallback = true)
        {
            var path = Path.Combine(webRootPath, "data", "documents.json");
            try
            {
                using var stream = new FileStream(path, FileMode.Open, FileAccess.Read, FileShare.ReadWrite | FileShare.Delete);
                return JsonSerializer.Deserialize<AboutDocumentsData>(stream) ?? new AboutDocumentsData();
            }
            catch (FileNotFoundException) { }
            catch (DirectoryNotFoundException) { }
            catch (IOException) when (allowFallback) { }
            catch (JsonException) when (allowFallback) { }

            return new AboutDocumentsData();
        }
    }
}
