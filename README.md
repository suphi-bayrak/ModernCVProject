# ModernCVProject

Kişisel web sitesi ve yönetim paneli. ASP.NET Core (.NET 11), Razor Pages, Blazor Server, EF Core, SQL Server.

| Proje | Görevi |
| --- | --- |
| `Domain` | Varlıklar ve enum'lar |
| `Application` | İş kuralları, DTO'lar, doğrulama, yetki |
| `Infrastructure` | EF Core, migration'lar, Identity, e-posta, ilk içerik |
| `Admin` | Blazor yönetim paneli |
| `Web` | Site, REST API ve uygulamanın başlangıcı |
| `Tests` | xUnit testleri (gerçek SQL Server üzerinde) |

## Bilgisayarınızda çalıştırma

1. `ModernCVProject.slnx` dosyasını Visual Studio ile açın.
2. `ModernCVProject.Web` projesine sağ tıklayıp **Set as Startup Project** seçin ve F5'e basın.
3. Veritabanı LocalDB'de kendiliğinden oluşur ve ilk içerik eklenir.
4. `/admin/kurulum` adresinde yönetici hesabınızı oluşturun. Yerel kurulum anahtarı `appsettings.Development.json` içindeki `Setup:Key` değeridir.
5. İlk girişte ekrandaki kare kodu telefonunuzdaki doğrulama uygulamasıyla (Google Authenticator, Microsoft Authenticator) okutun ve kurtarma kodlarını kaydedin.

Testler: Visual Studio'da **Test Explorer** veya `dotnet test`. Her çalıştırma geçici bir veritabanı açar ve sonunda siler.

## Panelin adresi ve girişi

Panel yalnızca `Admin:Path` ayarındaki adreste açılır. Yerelde bu adres `/admin`. Sunucuda en az 12 karakterlik, tahmin edilemeyen bir ad seçin (harf, rakam, `-`, `_`). Ayar boş veya kısaysa panel kapalı kalır, site çalışır. Değişiklikten sonra uygulamayı yeniden başlatın. Gerçek adresi koda, GitHub'a veya siteye yazmayın.

Giriş iki adımlıdır: şifre, sonra telefondaki 6 haneli kod. Telefon değişirse panelde sağ üstteki menüden **Giriş güvenliği** penceresini açın.

## Diller

Site üç dilde açılır: Türkçe `/` (varsayılan), İngilizce `/en/`, Arapça `/ar/` (sağdan sola). Panel Türkçedir.

- İçerik metinleri panelden düzenlenir, her alanın Türkçesi, İngilizcesi ve Arapçası vardır. Arapçası boşsa İngilizcesi, o da boşsa Türkçesi görünür.
- Düğme, menü ve form metinleri `Pages/SiteTexts.cs` dosyasındadır.
- CV düğmesi her dilde o dilin dosyasını açar: `wwwroot/cv` klasöründeki `Suphi_Bayrak_CV_TR.pdf` ve sayfa resimleri `cv-tr-1.webp`, `cv-tr-2.webp`, `cv-tr-3.webp` gibi (kayıpsız WebP). CV değişince PDF ile birlikte resimleri de yenileyin.
- Arapçadan önce kurulmuş bir veritabanı ilk açılışta kendiliğinden yükselir. Değiştirmediğiniz metinlerin Arapçası eklenir, panelden değiştirdiklerinize dokunulmaz. Onların Arapçasını panelden yazın.

## Aydınlatma metni

İletişim formunun KVKK metni `/gizlilik`, `/en/privacy` ve `/ar/privacy` adreslerinde. Metinler `Pages/Shared/_PrivacyTr.cshtml`, `_PrivacyEn.cshtml` ve `_PrivacyAr.cshtml` dosyalarında. Formda, asistanda, saklamada veya e-posta gönderiminde bir şey değişirse metni ve tarihini de güncelleyin. Gmail ile ilgili satır, bildirimler Gmail ile gönderiliyorsa veya Gmail adresine geliyorsa kendiliğinden görünür. Bildirimler Outlook veya Hotmail adresine geliyorsa Microsoft satırı da kendiliğinden görünür. Yurt dışındaki başka bir e-posta hizmetine geçerseniz metne elle yazın.

## Robot doğrulaması (Google reCAPTCHA)

İletişim formundaki "Ben robot değilim" kutusu, iki anahtar da yazılıysa görünür. Anahtarlar boşsa form kutusuz çalışır. Kutu, ziyaretçi formu doldurmaya başlayınca yüklenir. Siteyi yalnızca gezenler Google'a bağlanmaz.

1. https://www.google.com/recaptcha/admin/create adresinde **v2**, **"Ben robot değilim" onay kutusu** türünü seçin. Alan adı olarak `suphibayrak.com` ve `localhost` yazın.
2. Bilgisayarınızda Web projesine sağ tıklayıp **Manage User Secrets** dosyasına ekleyin:
   `"Recaptcha": { "SiteKey": "...", "SecretKey": "..." }`
3. Sunucuda aynı bölümü `appsettings.Production.json` dosyasında doldurun ve uygulamayı yeniden başlatın.

`SecretKey` değerini `appsettings.json` dosyasına, GitHub'a veya sohbete yazmayın. Aydınlatma metnindeki Google bölümü anahtarlarla birlikte açılıp kapanır.

Google'a ulaşılamazsa form mesaj kabul etmez ve ziyaretçiye bunu söyler. Nedeni günlükte "reCAPTCHA" geçen satırdadır.

## AI Career Assistant (sohbet asistanı)

Sitenin köşesindeki asistan, CV hakkındaki soruları Claude API ile yanıtlar. API anahtarı yazılı değilse veya asistan panelden kapatılmışsa düğme ve aydınlatma metnindeki asistan bölümü görünmez.

1. https://platform.claude.com adresinde ön ödemeli kredi yükleyin ve bir API anahtarı oluşturun. Otomatik yüklemeyi kapalı bırakırsanız kredi bitince harcama durur.
2. Bilgisayarınızda Web projesine sağ tıklayıp **Manage User Secrets** dosyasına ekleyin: `"Assistant": { "ApiKey": "..." }`
3. Sunucuda aynı alanı `appsettings.Production.json` dosyasında doldurun ve uygulamayı yeniden başlatın. Sunucu `api.anthropic.com` adresine (443) çıkabilmelidir.

Anahtarı `appsettings.json` dosyasına, GitHub'a veya sohbete yazmayın.

**Panel, AI asistan sayfası:** açma ve kapama, yanıt dili, günlük soru ve aylık token sınırı, önerilen sorular, ek CV bilgileri, sistem promptu, davranış kuralları ve kullanım sayıları. Sayfayı yalnızca Yönetici rolü görür.

**Bilgi kaynağı:** Sitede yayınlanan içerik her soruda yeniden okunur. Sitede olmayan CV bilgileri paneldeki "Ek CV bilgileri" alanındadır. CV değişince bu alanı da güncelleyin. İlk metin `Infrastructure/Seed/assistant-cv.md` dosyasından gelir ve yalnızca bir kez eklenir.

**Güvenlik:** Değiştirilemeyen kurallar `Application/Assistant/AssistantPrompt.cs` dosyasındadır. Bir adresten 10 dakikada en fazla 15 soru sorulabilir. Soru metinleri veritabanına ve günlüğe yazılmaz. E-posta ayarlıysa soru ve yanıt yalnızca bildirim olarak site sahibine gider. Sohbet geçmişi şifreli olarak ziyaretçinin sekmesinde durur. Yapay zekâ yine de yanılabilir, yeni bir bilgi ekledikten sonra asistana birkaç soru sorup yanıtları okuyun.

**Başka bir modele veya firmaya geçme:** Model `Assistant:Model` ayarındadır. Başka bir firma için `IAiProvider` arayüzünü uygulayan bir sınıf yazıp `Infrastructure/DependencyInjection.cs` içinde `ClaudeProvider` yerine kaydedin. Firma adı aydınlatma metnine kendiliğinden geçer, metnin geri kalanını siz kontrol edin.

Asistan yanıt vermezse neden, günlükte "Yapay zekâ" geçen satırdadır.

## Veritabanını değiştirme

Varlıklarda değişiklik yapınca yeni bir migration ekleyin. Uygulama açılırken bekleyen migration'ları uygular.

```
dotnet tool restore
dotnet ef migrations add DegisiklikAdi -p src/ModernCVProject.Infrastructure -s src/ModernCVProject.Web
```

`Infrastructure/DependencyInjection.cs` içindeki uyumluluk düzeyi yayındaki veritabanı sunucusuna göre seçildi, sunucu yükseltilmeden değiştirmeyin.

## Yayına alma

1. Paketi üretin:
   `dotnet publish src/ModernCVProject.Web -c Release -r win-x64 --self-contained false -o yayin`
2. `appsettings.Production.ornek.json` dosyasını `appsettings.Production.json` adıyla kopyalayıp doldurun. Bu dosya `.gitignore` içindedir, GitHub'a göndermeyin ve kimseyle paylaşmayın.
3. Paketi ASP.NET Core destekleyen bir IIS sitesine yükleyin. Uygulama ilk açılışta tabloları oluşturur ve ilk içeriği ekler.

Yeni mesaj ve asistana sorulan her soru e-postayla bildirilir. Bildirimler `appsettings.Production.json` içindeki `Notifications:Email` adresine, bu ayar boşsa paneldeki **Site ayarları** sayfasında yazan adrese gider. Bu adres sitede görünmez, GitHub'a da yazmayın. `Smtp` bölümünde `Host` boşsa e-posta gönderilmez: mesajlar yine panele düşer, yanıtlar yalnızca kaydedilir.

Günlükler `App_Data/logs` klasöründedir. Klasöre yazma izni yoksa site çalışır, yalnızca günlük tutulmaz.
