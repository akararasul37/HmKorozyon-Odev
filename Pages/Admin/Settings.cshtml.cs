using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.Json;
using System.Threading.Tasks;
using HmKorozyon.Models;

namespace HmKorozyon.Pages.Admin
{
    [Authorize]
    public class SettingsModel : PageModel
    {
        private static readonly SemaphoreSlim AboutDocumentsWriteLock = new(1, 1);
        private static readonly Dictionary<string, string> AboutPdfFilePrefixes = new()
        {
            ["presentation"] = "HM_Firma_Tanitimi",
            ["catalog"] = "HM_Katalog",
            ["quality"] = "HM_Kalite_Belgeleri"
        };
        private readonly IWebHostEnvironment _env;
        private readonly ILogger<SettingsModel> _logger;

        public SettingsModel(IWebHostEnvironment env, ILogger<SettingsModel> logger)
        {
            _env = env;
            _logger = logger;
        }

        [BindProperty(SupportsGet = true)]
        public string SelectedPage { get; set; } = "anasayfa";

        [BindProperty(SupportsGet = true)]
        public string AboutTab { get; set; } = "pdf";

        public Dictionary<string, string> PageGroups { get; set; } = new Dictionary<string, string>
        {
            { "anasayfa", "Anasayfa" },
            { "hakkimizda", "Hakkımızda" },
            { "hizmetler", "Hizmetler" },
            { "seminerler", "Seminerler" },
            { "gizlilik", "Gizlilik Politikası" },
            { "iletisim", "İletişim & Altbilgi (Footer)" },
            { "genel", "Üst Menü & Genel" },
            { "referanslar", "Referanslarımız" },
            { "toplu-ayar", "Toplu Ayarlar (Global)" }
        };

        public Dictionary<string, Dictionary<string, string>> ContentData { get; set; } = new Dictionary<string, Dictionary<string, string>>();
        public List<string> CurrentPageKeys { get; set; } = new List<string>();
        public List<FileInfo> PageImages { get; set; } = new List<FileInfo>();

        [BindProperty]
        public string GlobalEmail { get; set; } = "info@hmkorozyon.com";

        public AboutDocumentsData AboutDocs { get; set; } = new AboutDocumentsData();

        public void OnGet()
        {
            if (!PageGroups.ContainsKey(SelectedPage))
            {
                SelectedPage = "anasayfa";
            }
            if (AboutTab is not ("pdf" or "certificates" or "texts" or "images"))
            {
                AboutTab = "pdf";
            }
            LoadData();
            if (SelectedPage == "hakkimizda")
            {
                LoadAboutDocuments();
            }
        }

        public IActionResult OnPostSaveContent(Dictionary<string, string> TrContent, Dictionary<string, string> EnContent, string SelectedPage)
        {
            // Load existing data first, to avoid overwriting keys not on this page
            var path = Path.Combine(_env.WebRootPath, "data", "content.json");
            var existingData = new Dictionary<string, Dictionary<string, string>>();
            if (System.IO.File.Exists(path))
            {
                var json = System.IO.File.ReadAllText(path);
                existingData = JsonSerializer.Deserialize<Dictionary<string, Dictionary<string, string>>>(json) ?? new Dictionary<string, Dictionary<string, string>>();
            }

            if (!existingData.ContainsKey("tr")) existingData["tr"] = new Dictionary<string, string>();
            if (!existingData.ContainsKey("en")) existingData["en"] = new Dictionary<string, string>();

            // Update only the keys coming from the form
            foreach (var kvp in TrContent)
            {
                if(!string.IsNullOrEmpty(kvp.Key))
                    existingData["tr"][kvp.Key] = kvp.Value;
            }
            foreach (var kvp in EnContent)
            {
                 if(!string.IsNullOrEmpty(kvp.Key))
                    existingData["en"][kvp.Key] = kvp.Value;
            }

            var jsonOptions = new JsonSerializerOptions { WriteIndented = true, Encoder = System.Text.Encodings.Web.JavaScriptEncoder.UnsafeRelaxedJsonEscaping };
            var jsonString = JsonSerializer.Serialize(existingData, jsonOptions);
            System.IO.File.WriteAllText(path, jsonString);

            TempData["Message"] = $"{PageGroups[SelectedPage]} içerikleri başarıyla güncellendi!";
            if (SelectedPage == "hakkimizda")
            {
                return RedirectToPage(new { SelectedPage, AboutTab = "texts" });
            }
            return RedirectToPage(new { SelectedPage = SelectedPage });
        }

        public async Task<IActionResult> OnPostUpdateImageAsync(IFormFile UploadFile, string TargetFileName, string SelectedPage)
        {
            if (UploadFile != null && UploadFile.Length > 0)
            {
                var folderPath = Path.Combine(_env.WebRootPath, "images");
                var filePath = Path.Combine(folderPath, TargetFileName);

                using (var stream = new FileStream(filePath, FileMode.Create))
                {
                    await UploadFile.CopyToAsync(stream);
                }

                TempData["Message"] = $"{TargetFileName} görseli başarıyla güncellendi.";
            }

            if (SelectedPage == "hakkimizda")
            {
                return RedirectToPage(new { SelectedPage, AboutTab = "images" });
            }
            return RedirectToPage(new { SelectedPage = SelectedPage });
        }

        private void LoadData()
        {
            var path = Path.Combine(_env.WebRootPath, "data", "content.json");
            if (System.IO.File.Exists(path))
            {
                var json = System.IO.File.ReadAllText(path);
                ContentData = JsonSerializer.Deserialize<Dictionary<string, Dictionary<string, string>>>(json) ?? new Dictionary<string, Dictionary<string, string>>();
                
                if (!ContentData.ContainsKey("tr")) ContentData["tr"] = new Dictionary<string, string>();
                if (!ContentData.ContainsKey("en")) ContentData["en"] = new Dictionary<string, string>();
                
                var allKeys = ContentData["tr"].Keys.Union(ContentData["en"].Keys).Distinct().ToList();

                if (SelectedPage == "anasayfa")
                {
                    CurrentPageKeys = allKeys.Where(k => k.StartsWith("hero-") || k == "section-services" || k == "section-products" || k == "section-references").ToList();
                }
                else if (SelectedPage == "hakkimizda")
                {
                    CurrentPageKeys = allKeys.Where(k => k.StartsWith("about-") || k.StartsWith("quality-") || k.StartsWith("catalog-") || k.StartsWith("cert-") || k.Contains("download") || k.StartsWith("menu-")).ToList();
                }
                else if (SelectedPage == "hizmetler")
                {
                    CurrentPageKeys = allKeys.Where(k => k.StartsWith("service-") || k.StartsWith("serv-cat-") || k == "section-services").ToList();
                }
                else if (SelectedPage == "seminerler")
                {
                    CurrentPageKeys = allKeys.Where(k => k.StartsWith("seminar-")).ToList();
                }
                else if (SelectedPage == "gizlilik")
                {
                    CurrentPageKeys = allKeys.Where(k => k.StartsWith("privacy-")).ToList();
                }
                else if (SelectedPage == "iletisim")
                {
                    CurrentPageKeys = allKeys.Where(k => k.StartsWith("contact-") || k.StartsWith("footer-") || k.StartsWith("top-")).ToList();
                }
                else if (SelectedPage == "genel")
                {
                    CurrentPageKeys = allKeys.Where(k => k.StartsWith("nav-") || k.StartsWith("menu-") || k.StartsWith("meta-") || k.StartsWith("prod-") || k.StartsWith("section-") || k == "click-enlarge" || k == "click-detail" || k == "back-btn" || k.StartsWith("theme-")).ToList();
                    var requiredProdKeys = new[] { "prod-ask-quote", "prod-download-ds", "prod-back-to-list" };
                    foreach (var key in requiredProdKeys)
                    {
                        if (!CurrentPageKeys.Contains(key))
                        {
                            CurrentPageKeys.Add(key);
                        }
                    }
                }
                else if (SelectedPage == "toplu-ayar")
                {
                    var globalPath = Path.Combine(_env.WebRootPath, "data", "global.json");
                    if (System.IO.File.Exists(globalPath))
                    {
                        try {
                            var globalJson = System.IO.File.ReadAllText(globalPath);
                            var globalData = JsonSerializer.Deserialize<Dictionary<string, string>>(globalJson);
                            if (globalData != null && globalData.ContainsKey("Email"))
                            {
                                GlobalEmail = globalData["Email"];
                            }
                        } catch {}
                    }
                    CurrentPageKeys = new List<string>();
                }

                LoadImagesForPage();
            }
        }

        private void LoadImagesForPage()
        {
            var generalPath = Path.Combine(_env.WebRootPath, "images");
            if (!Directory.Exists(generalPath)) Directory.CreateDirectory(generalPath);

            var allImages = new DirectoryInfo(generalPath).GetFiles("*.*")
                .Where(f => f.Extension.ToLower() == ".jpg" || f.Extension.ToLower() == ".png" || f.Extension.ToLower() == ".jpeg" || f.Extension.ToLower() == ".webp")
                .ToList();

            // Filter images superficially based on page semantics if possible
            if (SelectedPage == "anasayfa")
            {
                PageImages = allImages.Where(f => f.Name.ToLower().Contains("hero") || f.Name.ToLower().Contains("home") || f.Name.ToLower().Contains("bg")).ToList();
                LoadSliders();
            }
            else if (SelectedPage == "hakkimizda")
            {
                PageImages = allImages.Where(f => f.Name.ToLower().Contains("about") || f.Name.ToLower().Contains("cert") || f.Name.ToLower() == "hero_engineering.png").ToList();
            }
            else if (SelectedPage == "genel" || SelectedPage == "iletisim")
            {
                PageImages = allImages.Where(f => f.Name.ToLower().Contains("logo")).ToList();
            }
            else {
                 PageImages = new List<FileInfo>();
            }

            // If a page has no specific images matched, just show top 3 general images as fallback or show none
            if (!PageImages.Any() && SelectedPage == "anasayfa")
            {
                 PageImages = allImages.Take(5).ToList();
            }
            if (SelectedPage == "referanslar")
            {
                LoadReferences();
            }
        }

        /* SLIDER MANAGEMENT LOGIC */
        [BindProperty(SupportsGet = true)]
        public string SliderAction { get; set; } = "list"; // list, edit, add

        [BindProperty(SupportsGet = true)]
        public string EditSliderId { get; set; } = string.Empty;

        public List<SliderItem> Sliders { get; set; } = new List<SliderItem>();
        
        [BindProperty]
        public SliderItem CurrentSlider { get; set; } = new SliderItem();

        private void LoadSliders()
        {
            var path = Path.Combine(_env.WebRootPath, "data", "sliders.json");
            if (System.IO.File.Exists(path))
            {
                var json = System.IO.File.ReadAllText(path);
                Sliders = JsonSerializer.Deserialize<List<SliderItem>>(json) ?? new List<SliderItem>();
                Sliders = Sliders.OrderBy(s => s.OrderIndex).ToList();
            }

            if (SliderAction == "edit" && !string.IsNullOrEmpty(EditSliderId))
            {
                CurrentSlider = Sliders.FirstOrDefault(s => s.Id == EditSliderId) ?? new SliderItem();
            }
            else if (SliderAction == "add")
            {
                CurrentSlider.OrderIndex = (Sliders.Any() ? Sliders.Max(s => s.OrderIndex) : 0) + 1;
            }
        }

        private void SaveSliders()
        {
            Sliders = Sliders.OrderBy(s => s.OrderIndex).ToList();
            var jsonOptions = new JsonSerializerOptions { WriteIndented = true, Encoder = System.Text.Encodings.Web.JavaScriptEncoder.UnsafeRelaxedJsonEscaping };
            var path = Path.Combine(_env.WebRootPath, "data", "sliders.json");
            var jsonString = JsonSerializer.Serialize(Sliders, jsonOptions);
            System.IO.File.WriteAllText(path, jsonString);
        }

        public async Task<IActionResult> OnPostSaveSliderAsync(IFormFile ImageFile)
        {
            SelectedPage = "anasayfa";
            LoadSliders(); // Load existing into memory

            if (SliderAction == "add")
            {
                CurrentSlider.Id = "slider-" + System.Guid.NewGuid().ToString("N").Substring(0, 8);
            }

            string folderPath = Path.Combine(_env.WebRootPath, "images");
            if (!Directory.Exists(folderPath)) Directory.CreateDirectory(folderPath);

            if (ImageFile != null && ImageFile.Length > 0)
            {
                var fileName = $"hero_{CurrentSlider.Id}_{Path.GetFileName(ImageFile.FileName).Replace(" ", "")}";
                var filePath = Path.Combine(folderPath, fileName);
                
                using (var stream = new FileStream(filePath, FileMode.Create))
                {
                    await ImageFile.CopyToAsync(stream);
                }
                
                CurrentSlider.ImagePath = $"/images/{fileName}";
            }

            if (SliderAction == "add")
            {
                Sliders.Add(CurrentSlider);
            }
            else if (SliderAction == "edit")
            {
                var existing = Sliders.FirstOrDefault(s => s.Id == CurrentSlider.Id);
                if (existing != null)
                {
                    existing.Title = CurrentSlider.Title;
                    existing.Title_EN = CurrentSlider.Title_EN;
                    existing.Subtitle = CurrentSlider.Subtitle;
                    existing.Subtitle_EN = CurrentSlider.Subtitle_EN;
                    existing.Description = CurrentSlider.Description;
                    existing.Description_EN = CurrentSlider.Description_EN;
                    existing.ButtonText = CurrentSlider.ButtonText;
                    existing.ButtonText_EN = CurrentSlider.ButtonText_EN;
                    existing.ButtonLink = CurrentSlider.ButtonLink;
                    existing.OrderIndex = CurrentSlider.OrderIndex;
                    if (!string.IsNullOrEmpty(CurrentSlider.ImagePath))
                    {
                         existing.ImagePath = CurrentSlider.ImagePath;
                    }
                }
            }

            SaveSliders();
            TempData["Message"] = "Slider başarıyla kaydedildi.";
            return RedirectToPage(new { SelectedPage = "anasayfa", SliderAction = "list" });
        }
        
        public IActionResult OnPostDeleteSlider(string DeleteId)
        {
            SelectedPage = "anasayfa";
            LoadSliders(); // Load existing into memory
            
            var item = Sliders.FirstOrDefault(s => s.Id == DeleteId);
            if(item != null)
            {
                Sliders.Remove(item);
                SaveSliders();
                TempData["Message"] = "Slider başarıyla silindi.";
            }
            return RedirectToPage(new { SelectedPage = "anasayfa", SliderAction = "list" });
        }

        public IActionResult OnPostSaveGlobalSettings(string GlobalEmail)
        {
            var folderPath = Path.Combine(_env.WebRootPath, "data");
            if (!Directory.Exists(folderPath)) Directory.CreateDirectory(folderPath);
            
            var globalPath = Path.Combine(folderPath, "global.json");
            var globalData = new Dictionary<string, string> { { "Email", GlobalEmail } };
            
            var jsonOptions = new JsonSerializerOptions { WriteIndented = true };
            var jsonString = JsonSerializer.Serialize(globalData, jsonOptions);
            System.IO.File.WriteAllText(globalPath, jsonString);

            TempData["Message"] = "Toplu ayarlar başarıyla güncellendi!";
            return RedirectToPage(new { SelectedPage = "toplu-ayar" });
        }

        /* REFERENCE MANAGEMENT LOGIC */
        [BindProperty(SupportsGet = true)]
        public string ReferenceAction { get; set; } = "list"; // list, edit, add

        [BindProperty(SupportsGet = true)]
        public string EditReferenceId { get; set; } = string.Empty;

        public List<ReferenceItem> References { get; set; } = new List<ReferenceItem>();
        
        [BindProperty]
        public ReferenceItem CurrentReference { get; set; } = new ReferenceItem();

        private void LoadReferences()
        {
            var path = Path.Combine(_env.WebRootPath, "data", "references.json");
            if (System.IO.File.Exists(path))
            {
                var json = System.IO.File.ReadAllText(path);
                References = JsonSerializer.Deserialize<List<ReferenceItem>>(json) ?? new List<ReferenceItem>();
                References = References.OrderBy(r => r.OrderIndex).ToList();
            }
            else
            {
                // Default fallback if not exist
                References = new List<ReferenceItem>
                {
                    new ReferenceItem { Id = "ref-1", CompanyName = "BOTAŞ", LogoPath = "/images/botas.png", WebsiteLink = "https://www.botas.gov.tr/", OrderIndex = 1 },
                    new ReferenceItem { Id = "ref-2", CompanyName = "TPAO", LogoPath = "/images/tpao.png", WebsiteLink = "https://www.tpao.gov.tr/", OrderIndex = 2 },
                    new ReferenceItem { Id = "ref-3", CompanyName = "DSİ", LogoPath = "/images/dsi.png", WebsiteLink = "https://www.dsi.gov.tr/", OrderIndex = 3 },
                    new ReferenceItem { Id = "ref-4", CompanyName = "TEMSAN", LogoPath = "/images/temsan.png", WebsiteLink = "https://www.temsan.gov.tr/", OrderIndex = 4 }
                };
                SaveReferences();
            }

            if (ReferenceAction == "edit" && !string.IsNullOrEmpty(EditReferenceId))
            {
                CurrentReference = References.FirstOrDefault(r => r.Id == EditReferenceId) ?? new ReferenceItem();
            }
            else if (ReferenceAction == "add")
            {
                CurrentReference.OrderIndex = (References.Any() ? References.Max(r => r.OrderIndex) : 0) + 1;
            }
        }

        private void SaveReferences()
        {
            References = References.OrderBy(r => r.OrderIndex).ToList();
            var jsonOptions = new JsonSerializerOptions { WriteIndented = true, Encoder = System.Text.Encodings.Web.JavaScriptEncoder.UnsafeRelaxedJsonEscaping };
            var path = Path.Combine(_env.WebRootPath, "data", "references.json");
            var jsonString = JsonSerializer.Serialize(References, jsonOptions);
            System.IO.File.WriteAllText(path, jsonString);
        }

        public async Task<IActionResult> OnPostSaveReferenceAsync(IFormFile ImageFile)
        {
            SelectedPage = "referanslar";
            LoadReferences(); // Load existing into memory

            if (ReferenceAction == "add")
            {
                CurrentReference.Id = "ref-" + System.Guid.NewGuid().ToString("N").Substring(0, 8);
            }

            string folderPath = Path.Combine(_env.WebRootPath, "images");
            if (!Directory.Exists(folderPath)) Directory.CreateDirectory(folderPath);

            if (ImageFile != null && ImageFile.Length > 0)
            {
                var fileName = $"ref_{CurrentReference.Id}_{Path.GetFileName(ImageFile.FileName).Replace(" ", "")}";
                var filePath = Path.Combine(folderPath, fileName);
                
                using (var stream = new FileStream(filePath, FileMode.Create))
                {
                    await ImageFile.CopyToAsync(stream);
                }
                
                CurrentReference.LogoPath = $"/images/{fileName}";
            }

            if (ReferenceAction == "add")
            {
                References.Add(CurrentReference);
            }
            else if (ReferenceAction == "edit")
            {
                var existing = References.FirstOrDefault(r => r.Id == CurrentReference.Id);
                if (existing != null)
                {
                    existing.CompanyName = CurrentReference.CompanyName;
                    existing.WebsiteLink = CurrentReference.WebsiteLink;
                    existing.OrderIndex = CurrentReference.OrderIndex;
                    if (!string.IsNullOrEmpty(CurrentReference.LogoPath))
                    {
                         existing.LogoPath = CurrentReference.LogoPath;
                    }
                }
            }

            SaveReferences();
            TempData["Message"] = "Referans başarıyla kaydedildi.";
            return RedirectToPage(new { SelectedPage = "referanslar", ReferenceAction = "list" });
        }
        public IActionResult OnPostDeleteReference(string DeleteId)
        {
            SelectedPage = "referanslar";
            LoadReferences(); // Load existing into memory
            
            var item = References.FirstOrDefault(r => r.Id == DeleteId);
            if(item != null)
            {
                References.Remove(item);
                SaveReferences();
                TempData["Message"] = "Referans başarıyla silindi.";
            }
            return RedirectToPage(new { SelectedPage = "referanslar", ReferenceAction = "list" });
        }

        /* HAKKIMIZDA DÖKÜMANLARI VE PDF YÖNETİMİ */
        private void LoadAboutDocuments(bool allowFallback = true)
        {
            AboutDocs = AboutDocumentsData.Load(_env.WebRootPath, allowFallback);

            if (AboutDocs.QualityCertificates == null || !AboutDocs.QualityCertificates.Any())
            {
                AboutDocs.QualityCertificates = new List<CertificateItem>
                {
                    new CertificateItem { Id = "cert-1", Title = "ISO 9001:2015", Title_EN = "ISO 9001:2015", Description = "Kalite Yönetim Sistemi", Description_EN = "Quality Management System", FilePath = "/kalitebelgeleri/iso1.jpg", OrderIndex = 1 },
                    new CertificateItem { Id = "cert-2", Title = "ISO 14001:2015", Title_EN = "ISO 14001:2015", Description = "Çevre Yönetim Sistemi", Description_EN = "Environmental Management System", FilePath = "/kalitebelgeleri/iso2.jpg", OrderIndex = 2 },
                    new CertificateItem { Id = "cert-3", Title = "ISO 45001:2018", Title_EN = "ISO 45001:2018", Description = "İş Sağlığı ve Güvenliği", Description_EN = "Occupational Health and Safety", FilePath = "/kalitebelgeleri/iso3.jpg", OrderIndex = 3 },
                    new CertificateItem { Id = "cert-4", Title = "EPDK", Title_EN = "EMRA", Description = "Yapım ve Hizmet Sertifikası", Description_EN = "Construction and Service Certificate", FilePath = "/kalitebelgeleri/epdk1.jpg", OrderIndex = 4 },
                    new CertificateItem { Id = "cert-5", Title = "Marka Tescil", Title_EN = "Trademark Registration", Description = "HM KOROZYON", Description_EN = "HM CORROSION", FilePath = "/kalitebelgeleri/markat.jpg", OrderIndex = 5 },
                    new CertificateItem { Id = "cert-6", Title = "Diğer Belgeler", Title_EN = "Other Certificates", Description = "Resmi ve Kurumsal", Description_EN = "Official and Corporate", FilePath = "/kalitebelgeleri/tru.jpg", OrderIndex = 6 }
                };
            }
        }

        private string SaveAboutDocuments(bool syncPublish = true)
        {
            var jsonOptions = new JsonSerializerOptions { WriteIndented = true, Encoder = System.Text.Encodings.Web.JavaScriptEncoder.UnsafeRelaxedJsonEscaping };
            var docPath = Path.Combine(_env.WebRootPath, "data", "documents.json");
            var jsonString = JsonSerializer.Serialize(AboutDocs, jsonOptions);
            WriteDocumentSettings(docPath, jsonString);

            // Publish klasörü varsa orayı da anında eşitle
            var publishDocDir = Path.Combine(_env.ContentRootPath, "publish", "wwwroot", "data");
            if (syncPublish && Directory.Exists(publishDocDir))
            {
                try
                {
                    WriteDocumentSettings(Path.Combine(publishDocDir, "documents.json"), jsonString);
                }
                catch { }
            }

            return jsonString;
        }

        private static void WriteDocumentSettings(string path, string json)
        {
            var temporaryPath = path + "." + Guid.NewGuid().ToString("N") + ".tmp";
            try
            {
                System.IO.File.WriteAllText(temporaryPath, json);
                System.IO.File.Move(temporaryPath, path, overwrite: true);
            }
            finally
            {
                System.IO.File.Delete(temporaryPath);
            }
        }

        public async Task<IActionResult> OnPostSaveAboutPdfsAsync()
        {
            var files = (await Request.ReadFormAsync(HttpContext.RequestAborted)).Files;
            var uploads = new List<(string DocType, string Language, IFormFile File)>();

            foreach (var docType in AboutPdfFilePrefixes.Keys)
            {
                foreach (var language in new[] { "tr", "en" })
                {
                    var file = files.GetFile($"pdf-{docType}-{language}");
                    if (file != null && !string.IsNullOrEmpty(file.FileName))
                    {
                        uploads.Add((docType, language, file));
                    }
                }
            }

            return await SaveAboutPdfsAsync(uploads);
        }

        public Task<IActionResult> OnPostUploadAboutPdfAsync(IFormFile? PdfFile, string DocType, string Language)
        {
            return SaveAboutPdfsAsync(PdfFile == null ? [] : [(DocType, Language, PdfFile)]);
        }

        private async Task<IActionResult> SaveAboutPdfsAsync(IReadOnlyList<(string DocType, string Language, IFormFile File)> uploads)
        {
            var redirect = RedirectToPage(new { SelectedPage = "hakkimizda", AboutTab = "pdf" });

            if (uploads.Count == 0)
            {
                TempData["ErrorMessage"] = "Kaydetmek için en az bir PDF seçin.";
                return redirect;
            }

            if (uploads.Any(upload => upload.DocType == null || !AboutPdfFilePrefixes.ContainsKey(upload.DocType) ||
                                      upload.Language is not ("tr" or "en")))
            {
                TempData["ErrorMessage"] = "Lütfen geçerli bir belge türü ve dil seçin.";
                return redirect;
            }

            if (uploads.Any(upload => upload.File.Length == 0 ||
                                      !string.Equals(Path.GetExtension(upload.File.FileName), ".pdf", StringComparison.OrdinalIgnoreCase)))
            {
                TempData["ErrorMessage"] = "Lütfen .pdf uzantılı bir dosya seçin.";
                return redirect;
            }

            var savedFiles = new List<string>();
            var committed = false;
            await AboutDocumentsWriteLock.WaitAsync(HttpContext.RequestAborted);
            try
            {
                LoadAboutDocuments(allowFallback: false);
                var pdfFolder = Path.Combine(_env.WebRootPath, "pdf");
                Directory.CreateDirectory(pdfFolder);

                foreach (var (docType, language, file) in uploads)
                {
                    var prefix = AboutPdfFilePrefixes[docType];
                    var safeFileName = $"{prefix}_{language}_{DateTime.Now:yyyyMMdd_HHmmss}_{Guid.NewGuid():N}.pdf";
                    var fullPath = Path.Combine(pdfFolder, safeFileName);

                    await using (var stream = new FileStream(fullPath, FileMode.CreateNew))
                    {
                        savedFiles.Add(fullPath);
                        await file.CopyToAsync(stream, HttpContext.RequestAborted);
                    }

                    var relativePath = $"/pdf/{safeFileName}";
                    switch (docType, language)
                    {
                        case ("presentation", "tr"): AboutDocs.CompanyPresentationPdfTr = relativePath; break;
                        case ("presentation", "en"): AboutDocs.CompanyPresentationPdfEn = relativePath; break;
                        case ("catalog", "tr"): AboutDocs.CatalogPdfTr = relativePath; break;
                        case ("catalog", "en"): AboutDocs.CatalogPdfEn = relativePath; break;
                        case ("quality", "tr"): AboutDocs.QualityPdfTr = relativePath; break;
                        case ("quality", "en"): AboutDocs.QualityPdfEn = relativePath; break;
                    }
                }

                var json = SaveAboutDocuments(syncPublish: false);
                committed = true;
                TempData["Message"] = "Seçilen PDF’ler kaydedildi ve ziyaretçi sayfaları güncellendi.";

                var publishWebRoot = Path.Combine(_env.ContentRootPath, "publish", "wwwroot");
                if (Directory.Exists(publishWebRoot))
                {
                    var publishPdfDir = Path.Combine(publishWebRoot, "pdf");
                    var publishDataDir = Path.Combine(publishWebRoot, "data");
                    Directory.CreateDirectory(publishPdfDir);
                    Directory.CreateDirectory(publishDataDir);
                    var pdfPaths = AboutPdfFilePrefixes.Keys
                        .Select(AboutDocs.GetPdfPaths)
                        .SelectMany(pdf => new[] { pdf.Tr, pdf.En })
                        .Distinct(StringComparer.OrdinalIgnoreCase);
                    foreach (var pdfPath in pdfPaths)
                    {
                        var fileName = Path.GetFileName(pdfPath);
                        if (fileName.Length > 0 && pdfPath == $"/pdf/{fileName}")
                        {
                            var publishFilePath = Path.Combine(publishPdfDir, fileName);
                            if (!System.IO.File.Exists(publishFilePath))
                            {
                                System.IO.File.Copy(Path.Combine(pdfFolder, fileName), publishFilePath);
                            }
                        }
                    }
                    WriteDocumentSettings(Path.Combine(publishDataDir, "documents.json"), json);
                }
            }
            catch (Exception ex) when (ex is IOException or UnauthorizedAccessException or JsonException)
            {
                _logger.LogError(ex, "Hakkımızda PDF dosyaları kaydedilirken hata oluştu.");
                if (committed)
                {
                    TempData["WarningMessage"] = "PDF’ler bu sitede güncellendi. Yerel yayın klasörü eşitlenemedi.";
                }
                else
                {
                    TempData["ErrorMessage"] = "PDF’ler kaydedilemedi. Ziyaretçi sayfalarında mevcut dosyalar gösteriliyor.";
                }
            }
            finally
            {
                if (!committed)
                {
                    foreach (var fullPath in savedFiles)
                    {
                        try
                        {
                            System.IO.File.Delete(fullPath);
                        }
                        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
                        {
                            _logger.LogWarning(ex, "Tamamlanmamış PDF yüklemesi silinemedi.");
                        }
                    }
                }
                AboutDocumentsWriteLock.Release();
            }

            return redirect;
        }

        public async Task<IActionResult> OnPostUpdateCertificateAsync(string CertId, string Title, string? Title_EN, string Description, string? Description_EN, int? OrderIndex, IFormFile? CertFile)
        {
            await AboutDocumentsWriteLock.WaitAsync(HttpContext.RequestAborted);
            try
            {
                LoadAboutDocuments(allowFallback: false);
                var cert = AboutDocs.QualityCertificates.FirstOrDefault(c => c.Id == CertId);
                if (cert != null)
                {
                    cert.Title = Title?.Trim() ?? cert.Title;
                    cert.Title_EN = Title_EN?.Trim() ?? cert.Title_EN;
                    cert.Description = Description?.Trim() ?? cert.Description;
                    cert.Description_EN = Description_EN?.Trim() ?? cert.Description_EN;
                    if (OrderIndex.HasValue) cert.OrderIndex = OrderIndex.Value;

                    if (CertFile != null && CertFile.Length > 0)
                    {
                        var ext = Path.GetExtension(CertFile.FileName).ToLowerInvariant();
                        var isPdf = ext == ".pdf";
                        var targetFolder = isPdf
                            ? Path.Combine(_env.WebRootPath, "pdf")
                            : Path.Combine(_env.WebRootPath, "kalitebelgeleri");

                        if (!Directory.Exists(targetFolder)) Directory.CreateDirectory(targetFolder);

                        var safeName = $"cert_{CertId}_{System.DateTime.Now:yyyyMMdd_HHmmss}{ext}";
                        var fullPath = Path.Combine(targetFolder, safeName);

                        using (var stream = new FileStream(fullPath, FileMode.Create))
                        {
                            await CertFile.CopyToAsync(stream);
                        }

                        cert.FilePath = isPdf ? $"/pdf/{safeName}" : $"/kalitebelgeleri/{safeName}";

                        // Publish klasörüne de kopyala
                        var publishTargetFolder = isPdf
                            ? Path.Combine(_env.ContentRootPath, "publish", "wwwroot", "pdf")
                            : Path.Combine(_env.ContentRootPath, "publish", "wwwroot", "kalitebelgeleri");
                        if (Directory.Exists(publishTargetFolder))
                        {
                            try { System.IO.File.Copy(fullPath, Path.Combine(publishTargetFolder, safeName), true); } catch { }
                        }
                    }

                    SaveAboutDocuments();
                    TempData["Message"] = $"'{cert.Title}' belgesi başarıyla güncellendi!";
                }

                return RedirectToPage(new { SelectedPage = "hakkimizda", AboutTab = "certificates" });
            }
            finally
            {
                AboutDocumentsWriteLock.Release();
            }
        }

        public async Task<IActionResult> OnPostAddCertificateAsync(string Title, string? Title_EN, string Description, string? Description_EN, IFormFile CertFile)
        {
            await AboutDocumentsWriteLock.WaitAsync(HttpContext.RequestAborted);
            try
            {
                LoadAboutDocuments(allowFallback: false);

                if (string.IsNullOrWhiteSpace(Title) || CertFile == null || CertFile.Length == 0)
                {
                    TempData["ErrorMessage"] = "Lütfen belge başlığı ve dosyası giriniz.";
                    return RedirectToPage(new { SelectedPage = "hakkimizda", AboutTab = "certificates" });
                }

                var ext = Path.GetExtension(CertFile.FileName).ToLowerInvariant();
                var isPdf = ext == ".pdf";
                var targetFolder = isPdf
                    ? Path.Combine(_env.WebRootPath, "pdf")
                    : Path.Combine(_env.WebRootPath, "kalitebelgeleri");

                if (!Directory.Exists(targetFolder)) Directory.CreateDirectory(targetFolder);

                var certId = "cert-" + System.Guid.NewGuid().ToString("N").Substring(0, 6);
                var safeName = $"{certId}_{System.DateTime.Now:yyyyMMdd_HHmmss}{ext}";
                var fullPath = Path.Combine(targetFolder, safeName);

                using (var stream = new FileStream(fullPath, FileMode.Create))
                {
                    await CertFile.CopyToAsync(stream);
                }

                var newCert = new CertificateItem
                {
                    Id = certId,
                    Title = Title.Trim(),
                    Title_EN = Title_EN?.Trim() ?? Title.Trim(),
                    Description = Description?.Trim() ?? "",
                    Description_EN = Description_EN?.Trim() ?? "",
                    FilePath = isPdf ? $"/pdf/{safeName}" : $"/kalitebelgeleri/{safeName}",
                    OrderIndex = (AboutDocs.QualityCertificates.Any() ? AboutDocs.QualityCertificates.Max(c => c.OrderIndex) : 0) + 1
                };

                AboutDocs.QualityCertificates.Add(newCert);
                SaveAboutDocuments();

                // Publish klasörüne de kopyala
                var publishTargetFolder = isPdf
                    ? Path.Combine(_env.ContentRootPath, "publish", "wwwroot", "pdf")
                    : Path.Combine(_env.ContentRootPath, "publish", "wwwroot", "kalitebelgeleri");
                if (Directory.Exists(publishTargetFolder))
                {
                    try { System.IO.File.Copy(fullPath, Path.Combine(publishTargetFolder, safeName), true); } catch { }
                }

                TempData["Message"] = "Yeni kalite belgesi başarıyla eklendi!";
                return RedirectToPage(new { SelectedPage = "hakkimizda", AboutTab = "certificates" });
            }
            finally
            {
                AboutDocumentsWriteLock.Release();
            }
        }

        public async Task<IActionResult> OnPostDeleteCertificateAsync(string CertId)
        {
            await AboutDocumentsWriteLock.WaitAsync(HttpContext.RequestAborted);
            try
            {
                LoadAboutDocuments(allowFallback: false);
                var cert = AboutDocs.QualityCertificates.FirstOrDefault(c => c.Id == CertId);
                if (cert != null)
                {
                    AboutDocs.QualityCertificates.Remove(cert);
                    SaveAboutDocuments();
                    TempData["Message"] = $"'{cert.Title}' belgesi silindi.";
                }

                return RedirectToPage(new { SelectedPage = "hakkimizda", AboutTab = "certificates" });
            }
            finally
            {
                AboutDocumentsWriteLock.Release();
            }
        }
    }

    public class ReferenceItem
    {
        public string Id { get; set; } = string.Empty;
        public string CompanyName { get; set; } = string.Empty;
        public string WebsiteLink { get; set; } = string.Empty;
        public string LogoPath { get; set; } = string.Empty;
        public int OrderIndex { get; set; }
    }

    public class SliderItem
    {
        public string Id { get; set; } = string.Empty;
        public string Title { get; set; } = string.Empty;
        public string Title_EN { get; set; } = string.Empty;
        public string Subtitle { get; set; } = string.Empty;
        public string Subtitle_EN { get; set; } = string.Empty;
        public string Description { get; set; } = string.Empty;
        public string Description_EN { get; set; } = string.Empty;
        public string ButtonText { get; set; } = string.Empty;
        public string ButtonText_EN { get; set; } = string.Empty;
        public string ButtonLink { get; set; } = string.Empty;
        public string ImagePath { get; set; } = string.Empty;
        public int OrderIndex { get; set; }
    }
}
