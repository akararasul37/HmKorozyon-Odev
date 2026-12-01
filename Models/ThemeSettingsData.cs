namespace HmKorozyon.Models
{
    public class ThemeColors
    {
        public string BgBody { get; set; } = string.Empty;
        public string TextBody { get; set; } = string.Empty;
        public string BgDark { get; set; } = string.Empty;
        public string BgSecondary { get; set; } = string.Empty;
        public string BgServices { get; set; } = string.Empty;
        public string BgCard { get; set; } = string.Empty;
        public string BorderColor { get; set; } = string.Empty;

        public string BgTopbar { get; set; } = string.Empty;
        public string TextTopbar { get; set; } = string.Empty;
        public string BgFooter { get; set; } = string.Empty;
        public string TextFooter { get; set; } = string.Empty;

        public string BgHeader { get; set; } = string.Empty;
        public string TextHeader { get; set; } = string.Empty;
        public string BgMenu { get; set; } = string.Empty;
        public string TextMenu { get; set; } = string.Empty;
        public string TextNav { get; set; } = string.Empty;
        public string BgHero { get; set; } = string.Empty;
        public string TextHero { get; set; } = string.Empty;
        public string HeroSubtitleColor { get; set; } = string.Empty;
        
        // --- Butonlar (Daha Granular) ---
        public string BtnPrimaryBg { get; set; } = string.Empty;
        public string BtnPrimaryText { get; set; } = string.Empty;
        public string BtnPrimaryHoverBg { get; set; } = string.Empty;
        public string BtnPrimaryHoverText { get; set; } = string.Empty;

        public string BtnSecondaryBg { get; set; } = string.Empty;
        public string BtnSecondaryText { get; set; } = string.Empty;
        public string BtnSecondaryHoverBg { get; set; } = string.Empty;
        public string BtnSecondaryHoverText { get; set; } = string.Empty;

        // --- Eski Buton Alanları (Geriye Dönük Uyumluluk için tutulabilir veya yeni sistemle değiştirilebilir) ---
        public string BtnBg { get; set; } = string.Empty;
        public string BtnText { get; set; } = string.Empty;
        public string BtnHoverBg { get; set; } = string.Empty;
        public string BtnHoverText { get; set; } = string.Empty;

        // --- Etkileşim & Navigasyon ---
        public string HoverPrimary { get; set; } = string.Empty;
        public string HoverSecondary { get; set; } = string.Empty;
        public string LinkColor { get; set; } = string.Empty;
        public string LinkHoverColor { get; set; } = string.Empty;
        public string MenuHoverBg { get; set; } = string.Empty;
        public string MenuHoverText { get; set; } = string.Empty;
        public string NavActiveColor { get; set; } = string.Empty;
        
        // --- Kartlar & Bileşenler ---
        public string CardTitleColor { get; set; } = string.Empty;
        public string CardHoverBg { get; set; } = string.Empty;
        public string IconColor { get; set; } = string.Empty;
        public string LogoAccentColor { get; set; } = string.Empty;
        public string HeaderSubtitleColor { get; set; } = string.Empty;

        // --- Formlar & Girdiler ---
        public string InputBg { get; set; } = string.Empty;
        public string InputText { get; set; } = string.Empty;
        public string InputBorder { get; set; } = string.Empty;
        public string InputFocusBorder { get; set; } = string.Empty;
        
        // --- Ekstra ---
        public string SectionTitleColor { get; set; } = string.Empty;
        public string SectionSubtitleColor { get; set; } = string.Empty;
        public string HeaderBorderColor { get; set; } = string.Empty;
        public string MenuTitleColor { get; set; } = string.Empty;
        public string FooterBorderColor { get; set; } = string.Empty;
        public string FooterBottomBorderColor { get; set; } = string.Empty;
        public string FooterTitleColor { get; set; } = string.Empty;
        public string FooterLinkColor { get; set; } = string.Empty;
        public string FooterLogoMainColor { get; set; } = string.Empty;
        public string FooterLogoAccentColor { get; set; } = string.Empty;
        public string FooterSocialBg { get; set; } = string.Empty;
        public string FooterSocialColor { get; set; } = string.Empty;
        public string FooterBottomTextColor { get; set; } = string.Empty;
        public string BreadcrumbBg { get; set; } = string.Empty;
        public string BreadcrumbText { get; set; } = string.Empty;
        public string BreadcrumbActiveText { get; set; } = string.Empty;
    }

    public class ThemeModel
    {
        public string Id { get; set; } = string.Empty;
        public string Type { get; set; } = "light"; // "light" or "dark"
        public string Name { get; set; } = string.Empty;
        public ThemeColors Colors { get; set; } = new ThemeColors();
    }

    public class ThemeSettingsData
    {
        public string ActiveLightThemeId { get; set; } = "default-light";
        public string ActiveDarkThemeId { get; set; } = "default-dark";
        public List<ThemeModel> Themes { get; set; } = new List<ThemeModel>();
    }
}
