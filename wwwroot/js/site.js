// Please see documentation at https://learn.microsoft.com/aspnet/core/client-side/bundling-and-minification
// for details on configuring this project to bundle and minify static web assets.

// Write your JavaScript code.

$(document).ready(function () {
    // --- Localization ---
    let translations = {};
    const preferredLang = localStorage.getItem('preferred-lang') || 'tr';

    function applyPdfLanguage(lang) {
        document.querySelectorAll('[data-pdf-tr]').forEach((panel) => {
            const path = lang === 'en' ? panel.dataset.pdfEn : panel.dataset.pdfTr;
            const preview = panel.querySelector('[data-pdf-preview]');
            const download = panel.querySelector('[data-pdf-download]');

            panel.hidden = !path;
            preview.parentElement.hidden = !path;
            if (path) {
                if (preview.getAttribute('src') !== path) {
                    preview.setAttribute('src', path);
                }
                download.setAttribute('href', path);
            } else {
                preview.removeAttribute('src');
                download.removeAttribute('href');
            }
        });
    }

    function loadTranslations() {
        $.getJSON('/data/content.json?v=' + new Date().getTime(), function (data) {
            translations = data;
            // Initialize with default language (tr) or saved preference
            applyTranslations(localStorage.getItem('preferred-lang') || 'tr');
        }).fail(function () {
            console.error("Could not load translations.");
        });
    }

    function applyTranslations(lang) {
        if (!translations[lang]) return;

        $('[data-lang]').each(function () {
            const key = $(this).attr('data-lang');
            const translation = translations[lang][key];
            if (translation !== undefined && translation !== null) {
                // Handle meta tags (content attribute)
                if ($(this).is('meta')) {
                    $(this).attr('content', translation);
                    return;
                }

                // If it has a title attribute, translate the title
                if ($(this).attr('title')) {
                    $(this).attr('title', translation);
                }

                if ($(this).is('input') || $(this).is('textarea')) {
                    $(this).val(translation);
                } else if ($(this).find('i').length > 0 && !$(this).text().trim()) {
                    // Icon container - don't overwrite
                } else if (translation.includes('<') || $(this).html().includes('<')) {
                    $(this).html(translation);
                } else {
                    $(this).text(translation);
                }
            }
        });

        // Dynamic content from other JSONs (Sliders, Products)
        $('[data-tr][data-en], [data-lang-tr][data-lang-en]').each(function () {
            let val = $(this).attr('data-' + lang);
            if (val === undefined || val === null || val.trim() === '') {
                val = $(this).attr('data-lang-' + lang);
            }
            
            // Fallback to Turkish if the translation is completely empty
            if (val === undefined || val === null || val.trim() === '') {
                val = $(this).attr('data-tr') || $(this).attr('data-lang-tr');
            }
            
            if (val !== undefined && val !== null) {
                if (val.includes('<') || $(this).html().includes('<')) {
                    $(this).html(val);
                } else {
                    $(this).text(val);
                }
            }
            
            // Handle alt for images if they have data-tr-alt
            if ($(this).is('img')) {
                let altVal = $(this).attr('data-' + lang + '-alt');
                if (!altVal || altVal.trim() === '') {
                    altVal = $(this).attr('data-lang-' + lang + '-alt');
                }
                if (!altVal || altVal.trim() === '') {
                    altVal = $(this).attr('data-tr-alt') || $(this).attr('data-lang-tr-alt');
                }
                if (altVal) {
                    $(this).attr('alt', altVal);
                }
            }
        });

        // Update active flag
        $('.lang-btn').removeClass('active');
        $(`.lang-btn[data-lang="${lang}"]`).addClass('active');
    }

    // Load translations on start
    applyPdfLanguage(preferredLang);
    loadTranslations();

    // Language Switcher Click Event
    $('.lang-btn').click(function () {
        const selectedLang = $(this).data('lang');
        localStorage.setItem('preferred-lang', selectedLang);
        applyPdfLanguage(selectedLang);
        applyTranslations(selectedLang);
    });

    // --- Theme Toggle ---
    const themeToggleBtn = $("#theme-toggle");
    const themeIcon = themeToggleBtn.find("i");
    const htmlElement = $("html"); // Applying to html usually best, or body

    function setTheme(theme) {
        if (theme === "dark") {
            htmlElement.attr("data-theme", "dark");
            themeIcon.removeClass("fa-moon").addClass("fa-sun");
        } else {
            htmlElement.removeAttr("data-theme");
            themeIcon.removeClass("fa-sun").addClass("fa-moon");
        }
        localStorage.setItem("theme", theme);
    }

    themeToggleBtn.click(function () {
        if (htmlElement.attr("data-theme") === "dark") {
            setTheme("light");
        } else {
            setTheme("dark");
        }
    });

    // Load saved theme
    const savedTheme = localStorage.getItem("theme");
    // Standard is light now as per request "beyaz temalı bir şey yap full". 
    // If user has no preference, default is light (which entails doing nothing as checks look for data-theme="dark").
    if (savedTheme === "dark") {
        setTheme("dark");
    }

    // --- Hero Slider ---
    const slides = $(".hero-slide");
    const navPrev = $(".hero-prev");
    const navNext = $(".hero-next");
    let currentSlide = 0;
    const slideInterval = 10000; // 10 seconds as requested
    let slideTimer;

    function showSlide(index) {
        slides.removeClass("active");
        slides.eq(index).addClass("active");
        currentSlide = index;
    }

    function nextSlide() {
        let next = (currentSlide + 1) % slides.length;
        showSlide(next);
    }

    function prevSlide() {
        let prev = (currentSlide - 1 + slides.length) % slides.length;
        showSlide(prev);
    }

    function startTimer() {
        slideTimer = setInterval(nextSlide, slideInterval);
    }

    function resetTimer() {
        clearInterval(slideTimer);
        startTimer();
    }

    // Initialize
    startTimer();

    // Manual Navigation
    navNext.click(function () {
        nextSlide();
        resetTimer();
    });

    navPrev.click(function () {
        prevSlide();
        resetTimer();
    });

    // Mobile Dropdown Toggle Fix
    $('.navbar-nav .dropdown-toggle').click(function (e) {
        if (window.innerWidth < 992) {
            e.preventDefault();
            var $menu = $(this).next('.dropdown-menu');
            $('.dropdown-menu').not($menu).removeClass('show');
            $menu.toggleClass('show');
        }
    });

    // --- Kaynak Kodu / Güvenlik Koruması (GEÇİCİ OLARAK KAPATILDI) ---
    // Sağ tık kapatma
    // document.addEventListener('contextmenu', event => event.preventDefault());

    // Kısayol tuşlarını kapatma
    /*
    document.onkeydown = function (e) {
        // F12 Kapatma
        if (e.keyCode === 123) {
            return false;
        }
        // Ctrl+Shift+I (Geliştirici Araçları) Kapatma
        if (e.ctrlKey && e.shiftKey && e.keyCode === 73) {
            return false;
        }
        // Ctrl+Shift+J (Konsol) Kapatma
        if (e.ctrlKey && e.shiftKey && e.keyCode === 74) {
            return false;
        }
        // Ctrl+U (Sayfa Kaynağını Görüntüle) Kapatma
        if (e.ctrlKey && e.keyCode === 85) {
            return false;
        }
        // Ctrl+S (Sayfayı Kaydet) Kapatma
        if (e.ctrlKey && e.keyCode === 83) {
            return false;
        }
    };
    */
});
