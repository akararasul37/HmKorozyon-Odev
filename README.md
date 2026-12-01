# HM Korozyon - Kurumsal Web Sitesi & Yönetim Paneli Projesi

HM Korozyon firması için sıfırdan tasarlanıp geliştirilmiş; modern, dinamik ve tam yönetilebilir kurumsal web uygulaması portfolyo projesi. 

## Kaynak kod ve yerel kurulum

Uygulama .NET 10 hedefleyen ASP.NET Core Razor Pages projesidir. Ürün ve blog yönetimi panelde kayıt ekleme, listeleme, güncelleme ve silme işlemlerini destekler. Spam mesajları PostgreSQL kullanır. Eski SQLite verileri için geçiş kodu bulunmaktadır.

.NET SDK ile proje dizininde şu komutları çalıştırın:

```sh
dotnet restore HmKorozyon.sln
dotnet run --project HmKorozyon.csproj --launch-profile http
```

Uygulamanın yazdırdığı yerel adresi açın. Yönetim paneline `/Login` üzerinden erişilir.

Yönetici, PostgreSQL ve reCAPTCHA ayarlarını yerel ortam değişkenleriyle veya barındırma sağlayıcısının gizli ayarlarıyla tanımlayın. `appsettings.json` dosyasındaki ilgili alanlar boş bırakılmıştır.

| Ortam değişkeni | Kullanımı |
| --- | --- |
| `AdminSettings__Username` ve `AdminSettings__Password` | Yönetim paneli |
| `ConnectionStrings__SpamDatabase` | PostgreSQL bağlantısı |
| `Recaptcha__SiteKey` ve `Recaptcha__SecretKey` | İletişim formu doğrulaması |

Yönetici erişimi için iki yönetici ayarı da gereklidir. PostgreSQL veya reCAPTCHA yapılandırılmadan halka açık içerik sayfaları açılabilir. İlgili form ve veritabanı akışlarını denemek için kendi test ayarlarınızı kullanın.

Canlı site: [HM Korozyon](https://www.hmkorozyon.com/)

## 🚀 Proje Özeti ve Özellikler

Bu proje, bir firmanın kurumsal kimliğini en iyi şekilde yansıtacak ve içeriklerini kolayca yönetebilmesini sağlayacak şekilde geliştirilmiştir.

- **Modern ve Duyarlı (Responsive) Tasarım:** Masaüstü, tablet ve mobil cihazlarla tam uyumlu, kullanıcı dostu şık arayüz.
- **Karanlık/Aydınlık Tema:** Kullanıcının tercihine göre anında değişebilen, modern dinamik tema sistemi.
- **Çoklu Dil Desteği:** Türkçe ve İngilizce (TR/EN) dillerinde içerik sunma altyapısı.
- **Dinamik İçerik Yönetimi:** Sitedeki slider, ürünler, hizmetler ve diğer tüm kurumsal bilgilerin yönetilebildiği, kullanımı kolay Admin Paneli.
- **Güvenli Yönetici Erişimi:** Cookie tabanlı Authentication ile korunan güvenli yönetim arayüzü.
- **Gerçek Zamanlı İletişim (SignalR):** Altyapıda kullanılan SignalR teknolojisi ile anında veri akışı ve anlık bildirim kapasitesi.
- **SEO ve Performans:** Arama motoru optimizasyonu (SEO) standartlarına uygun etiketlemeler ve yüksek performanslı sayfa yükleme süreleri.

## 🛠️ Kullanılan Teknolojiler

Projenin geliştirilmesinde en güncel web teknolojileri kullanılmıştır:

- **Backend:** C# / ASP.NET Core (Razor Pages)
- **Frontend:** HTML5, CSS3, JavaScript (ES6+)
- **Gerçek Zamanlı İletişim:** ASP.NET Core SignalR
- **Kimlik Doğrulama:** Cookie tabanlı Authentication
- **Tasarım Araçları:** Özel CSS (Tailwind/Bootstrap olmadan tamamen özelleştirilmiş stil yapısı) ve FontAwesome İkonları

## 📸 Ekran Görüntüleri
[Ana Sayfa Gündüz] 
<img width="1919" height="943" alt="image" src="https://github.com/user-attachments/assets/7c15a323-ad45-4d14-8d0f-92ff86fa31db" />

[Ana Sayfa Gece]
<img width="1919" height="945" alt="image" src="https://github.com/user-attachments/assets/e96696dd-21ae-40c4-ab1c-e8dba0e4e374" />
[Ürünlerimiz Kategori Kısmı]
<img width="1919" height="943" alt="image" src="https://github.com/user-attachments/assets/e0447d66-46a3-4e69-b180-ee72a44053b9" />
[Telefon Uyumluluk Görünüm]
<img width="381" height="822" alt="image" src="https://github.com/user-attachments/assets/d1d2a5ae-27a4-4e5d-8c02-a78e4ef2af98" />


- **Kullanıcı Arayüzü (Frontend):** Modern, akıcı ve bilgilendirici kurumsal yüz.
- **Yönetim Paneli (Backend):** Yetkililerin zorlanmadan veri ekleyip çıkarabildiği esnek arayüz.

## 💡 Geliştirici Notu

Bu proje, kurumsal ihtiyaçlara yönelik uçtan uca (Full-Stack) bir web çözümünün nasıl mimarilendirilebileceğini, veritabanı ile ön yüzün nasıl güvenli bir şekilde konuşturulabileceğini ve ASP.NET Core teknolojilerinin gücünü göstermektedir.

**Siteyi görüntülemek için http://31.56.47.11/  (Bu link geçicidir eğer kapalı bulduysanız link geçerliliğini yitirmiştir!)**
