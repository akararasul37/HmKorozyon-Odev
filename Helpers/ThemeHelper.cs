using System.IO;
using System.Text.Json;
using System.Linq;
using System.Text;
using HmKorozyon.Models;

namespace HmKorozyon.Helpers
{
    public static class ThemeHelper
    {
        private static ThemeSettingsData? GetThemeSettings(string webRootPath)
        {
            var path = Path.Combine(webRootPath, "data", "themes.json");
            if (!File.Exists(path)) return null;

            try
            {
                var json = File.ReadAllText(path);
                return JsonSerializer.Deserialize<ThemeSettingsData>(json, new JsonSerializerOptions { PropertyNameCaseInsensitive = true });
            }
            catch
            {
                return null;
            }
        }

        public static string GetThemeCssVariables(string webRootPath)
        {
            var settings = GetThemeSettings(webRootPath);
            if (settings == null || !settings.Themes.Any()) return string.Empty;

            var activeLight = settings.Themes.FirstOrDefault(t => t.Id == settings.ActiveLightThemeId) 
                              ?? settings.Themes.FirstOrDefault(t => t.Type == "light");
            
            var activeDark = settings.Themes.FirstOrDefault(t => t.Id == settings.ActiveDarkThemeId) 
                             ?? settings.Themes.FirstOrDefault(t => t.Type == "dark");

            var sb = new StringBuilder();
            sb.AppendLine("<style id=\"dynamic-theme-vars\">");

            if (activeLight != null)
            {
                sb.AppendLine(":root {");
                void AddVar(string name, string value) {
                    if(!string.IsNullOrEmpty(value)) sb.AppendLine($"    --{name}: {value};");
                }

                var c = activeLight.Colors;
                AddVar("bg-body", c.BgBody);
                AddVar("text-body", c.TextBody);
                AddVar("bg-dark", c.BgDark);
                AddVar("bg-secondary", c.BgSecondary);
                AddVar("bg-services", c.BgServices);
                AddVar("bg-card", c.BgCard);
                AddVar("border-color", c.BorderColor);
                
                AddVar("bg-topbar", c.BgTopbar);
                AddVar("text-topbar", c.TextTopbar);
                AddVar("bg-footer", c.BgFooter);
                AddVar("text-footer", c.TextFooter);
                
                AddVar("bg-header", c.BgHeader);
                AddVar("text-header", c.TextHeader);
                AddVar("bg-menu", c.BgMenu);
                AddVar("text-menu", c.TextMenu);
                AddVar("text-nav", c.TextNav);
                AddVar("bg-hero", c.BgHero);
                AddVar("text-hero", c.TextHero);
                AddVar("hero-subtitle", c.HeroSubtitleColor);

                AddVar("btn-primary-bg", c.BtnPrimaryBg);
                AddVar("btn-primary-text", c.BtnPrimaryText);
                AddVar("btn-primary-hover-bg", c.BtnPrimaryHoverBg);
                AddVar("btn-primary-hover-text", c.BtnPrimaryHoverText);
                
                AddVar("btn-secondary-bg", c.BtnSecondaryBg);
                AddVar("btn-secondary-text", c.BtnSecondaryText);
                AddVar("btn-secondary-hover-bg", c.BtnSecondaryHoverBg);
                AddVar("btn-secondary-hover-text", c.BtnSecondaryHoverText);

                AddVar("hover-primary", c.HoverPrimary);
                AddVar("hover-secondary", c.HoverSecondary);
                AddVar("link-color", c.LinkColor);
                AddVar("link-hover-color", c.LinkHoverColor);
                AddVar("menu-hover-bg", c.MenuHoverBg);
                AddVar("menu-hover-text", c.MenuHoverText);
                AddVar("nav-active-color", c.NavActiveColor);

                AddVar("card-title-color", c.CardTitleColor);
                AddVar("card-hover-bg", c.CardHoverBg);
                AddVar("icon-color", c.IconColor);
                AddVar("logo-accent-color", c.LogoAccentColor);
                AddVar("header-subtitle-color", c.HeaderSubtitleColor);
                AddVar("header-border-color", c.HeaderBorderColor);
                AddVar("menu-title-color", c.MenuTitleColor);
                AddVar("footer-border-color", c.FooterBorderColor);
                AddVar("footer-bottom-border-color", c.FooterBottomBorderColor);
                AddVar("footer-title-color", c.FooterTitleColor);
                AddVar("footer-link-color", c.FooterLinkColor);
                AddVar("footer-logo-main", c.FooterLogoMainColor);
                AddVar("footer-logo-accent", c.FooterLogoAccentColor);
                AddVar("footer-social-bg", c.FooterSocialBg);
                AddVar("footer-social-color", c.FooterSocialColor);
                AddVar("footer-bottom-text", c.FooterBottomTextColor);
                
                AddVar("input-bg", c.InputBg);
                AddVar("input-text", c.InputText);
                AddVar("input-border", c.InputBorder);
                AddVar("input-focus-border", c.InputFocusBorder);

                AddVar("section-title-color", c.SectionTitleColor);
                AddVar("section-subtitle-color", c.SectionSubtitleColor);
                AddVar("breadcrumb-bg", c.BreadcrumbBg);
                AddVar("breadcrumb-text", c.BreadcrumbText);
                AddVar("breadcrumb-active-text", c.BreadcrumbActiveText);

                // Compatibility fallbacks
                sb.AppendLine($"    --primary-color: {(!string.IsNullOrEmpty(c.BtnPrimaryBg) ? c.BtnPrimaryBg : "#154081")};");
                sb.AppendLine($"    --secondary-color: {(!string.IsNullOrEmpty(c.BtnSecondaryBg) ? c.BtnSecondaryBg : "#192a3d")};");
                sb.AppendLine($"    --accent-color: {(!string.IsNullOrEmpty(c.LogoAccentColor) ? c.LogoAccentColor : "#192a3d")};");
                sb.AppendLine($"    --text-color: {(!string.IsNullOrEmpty(c.TextBody) ? c.TextBody : "#6a7281")};");
                
                sb.AppendLine("}");
            }

            if (activeDark != null)
            {
                sb.AppendLine("[data-theme=\"dark\"] {");
                void AddVar(string name, string value) {
                    if(!string.IsNullOrEmpty(value)) sb.AppendLine($"    --{name}: {value} !important;");
                }

                var c = activeDark.Colors;
                AddVar("bg-body", (string.IsNullOrEmpty(c.BgBody) ? c.BgDark : c.BgBody));
                AddVar("text-body", (string.IsNullOrEmpty(c.TextBody) ? c.IconColor : c.TextBody));
                AddVar("bg-dark", c.BgDark);
                AddVar("bg-secondary", c.BgSecondary);
                AddVar("bg-services", c.BgServices);
                AddVar("bg-card", c.BgCard);
                AddVar("border-color", c.BorderColor);

                AddVar("bg-topbar", c.BgTopbar);
                AddVar("text-topbar", c.TextTopbar);
                AddVar("bg-footer", c.BgFooter);
                AddVar("text-footer", c.TextFooter);
                AddVar("bg-header", c.BgHeader);
                AddVar("text-header", c.TextHeader);
                AddVar("bg-menu", c.BgMenu);
                AddVar("text-menu", c.TextMenu);
                AddVar("text-nav", c.TextNav);
                AddVar("bg-hero", c.BgHero);
                AddVar("text-hero", c.TextHero);
                AddVar("hero-subtitle", c.HeroSubtitleColor);

                AddVar("btn-primary-bg", c.BtnPrimaryBg);
                AddVar("btn-primary-text", c.BtnPrimaryText);
                AddVar("btn-primary-hover-bg", c.BtnPrimaryHoverBg);
                AddVar("btn-primary-hover-text", c.BtnPrimaryHoverText);
                
                AddVar("btn-secondary-bg", c.BtnSecondaryBg);
                AddVar("btn-secondary-text", c.BtnSecondaryText);
                AddVar("btn-secondary-hover-bg", c.BtnSecondaryHoverBg);
                AddVar("btn-secondary-hover-text", c.BtnSecondaryHoverText);

                AddVar("link-color", c.LinkColor);
                AddVar("link-hover-color", c.LinkHoverColor);
                AddVar("menu-hover-bg", c.MenuHoverBg);
                AddVar("menu-hover-text", c.MenuHoverText);
                AddVar("nav-active-color", c.NavActiveColor);

                AddVar("card-title-color", c.CardTitleColor);
                AddVar("card-hover-bg", c.CardHoverBg);
                AddVar("icon-color", c.IconColor);
                AddVar("logo-accent-color", c.LogoAccentColor);
                AddVar("header-subtitle-color", c.HeaderSubtitleColor);
                AddVar("header-border-color", c.HeaderBorderColor);
                AddVar("menu-title-color", c.MenuTitleColor);
                AddVar("footer-border-color", c.FooterBorderColor);
                AddVar("footer-bottom-border-color", c.FooterBottomBorderColor);
                AddVar("footer-title-color", c.FooterTitleColor);
                AddVar("footer-link-color", c.FooterLinkColor);
                AddVar("footer-logo-main", c.FooterLogoMainColor);
                AddVar("footer-logo-accent", c.FooterLogoAccentColor);
                AddVar("footer-social-bg", c.FooterSocialBg);
                AddVar("footer-social-color", c.FooterSocialColor);
                AddVar("footer-bottom-text", c.FooterBottomTextColor);

                AddVar("input-bg", c.InputBg);
                AddVar("input-text", c.InputText);
                AddVar("input-border", c.InputBorder);
                AddVar("input-focus-border", c.InputFocusBorder);

                AddVar("section-title-color", c.SectionTitleColor);
                AddVar("section-subtitle-color", c.SectionSubtitleColor);
                AddVar("breadcrumb-bg", c.BreadcrumbBg);
                AddVar("breadcrumb-text", c.BreadcrumbText);
                AddVar("breadcrumb-active-text", c.BreadcrumbActiveText);
                
                // Compatibility fallbacks for dark mode
                sb.AppendLine($"    --primary-color: {(!string.IsNullOrEmpty(c.BtnPrimaryBg) ? c.BtnPrimaryBg : "#BB4A28")} !important;");
                sb.AppendLine($"    --secondary-color: {(!string.IsNullOrEmpty(c.BtnSecondaryBg) ? c.BtnSecondaryBg : "#334155")} !important;");
                sb.AppendLine($"    --text-color: {(!string.IsNullOrEmpty(c.TextBody) ? c.TextBody : "#94A3B8")} !important;");

                sb.AppendLine("}");
            }

            sb.AppendLine("</style>");
            return sb.ToString();
        }
    }
}
