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

Telefon kaybolursa:

1. Kod ekranında **Telefonum yanımda değil** bağlantısını açıp kurtarma kodlarınızdan biriyle girin.
2. Kurtarma kodu da yoksa ayar dosyasına geçici bir `Setup:Key` yazıp uygulamayı yeniden başlatın. Panel adresinizin sonuna `/kurulum` ekleyin, aynı e-postayla formu doldurun. Şifreniz yenilenir ve telefon yeniden tanıtılır. Sonra `Setup:Key` değerini boşaltın.
3. Başka kullanıcıların telefonunu yönetici, **Kullanıcılar** sayfasından sıfırlar.

## Diller

Site üç dilde açılır: Türkçe `/` (varsayılan), İngilizce `/en/`, Arapça `/ar/` (sağdan sola). Panel Türkçedir.

- İçerik metinleri panelden düzenlenir, her alanın Türkçesi, İngilizcesi ve Arapçası vardır. Arapçası boşsa İngilizcesi, o da boşsa Türkçesi görünür.
- Düğme, menü ve form metinleri `Pages/SiteTexts.cs` dosyasındadır.
- CV düğmesi her dilde o dilin dosyasını açar: `wwwroot/cv` klasöründeki `Suphi_Bayrak_CV_TR.pdf` ve sayfa resimleri `cv-tr-1.png`, `cv-tr-2.png`, `cv-tr-3.png` gibi. CV değişince PDF ile birlikte resimleri de yenileyin.
- Arapçadan önce kurulmuş bir veritabanı ilk açılışta kendiliğinden yükselir. Değiştirmediğiniz metinlerin Arapçası eklenir, panelden değiştirdiklerinize dokunulmaz. Onların Arapçasını panelden yazın.

## Aydınlatma metni

İletişim formunun KVKK metni `/gizlilik`, `/en/privacy` ve `/ar/privacy` adreslerinde. Metinler `Pages/Shared/_PrivacyTr.cshtml`, `_PrivacyEn.cshtml` ve `_PrivacyAr.cshtml` dosyalarında. Formda, asistanda, saklamada veya e-posta gönderiminde bir şey değişirse metni ve tarihini de güncelleyin. Gmail ile ilgili satır, bildirimler Gmail ile gönderiliyorsa veya Gmail adresine geliyorsa kendiliğinden görünür. Yurt dışındaki başka bir e-posta hizmetine geçerseniz metne elle yazın.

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

**Güvenlik:** Değiştirilemeyen kurallar `Application/Assistant/AssistantPrompt.cs` dosyasındadır. Bir adresten 10 dakikada en fazla 15 soru sorulabilir. Soru metinleri veritabanına ve günlüğe yazılmaz. Sohbet geçmişi şifreli olarak ziyaretçinin sekmesinde durur. Yapay zekâ yine de yanılabilir, yeni bir bilgi ekledikten sonra asistana birkaç soru sorup yanıtları okuyun.

**Başka bir modele veya firmaya geçme:** Model `Assistant:Model` ayarındadır. Başka bir firma için `IAiProvider` arayüzünü uygulayan bir sınıf yazıp `Infrastructure/DependencyInjection.cs` içinde `ClaudeProvider` yerine kaydedin. Firma adı aydınlatma metnine kendiliğinden geçer, metnin geri kalanını siz kontrol edin.

Asistan yanıt vermezse neden, günlükte "Yapay zekâ" geçen satırdadır.

## Veritabanını değiştirme

Varlıklarda değişiklik yapınca yeni bir migration ekleyin. Uygulama açılırken bekleyen migration'ları uygular.

```
dotnet tool restore
dotnet ef migrations add DegisiklikAdi -p src/ModernCVProject.Infrastructure -s src/ModernCVProject.Web
```

Hosting'deki sunucu SQL Server 2014. `Infrastructure/DependencyInjection.cs` içindeki uyumluluk düzeyi (120) bu yüzden var, sunucu yükseltilmeden değiştirmeyin.

## Yayına alma (Plesk)

Yayından önce sunucudaki `httpdocs` klasörünün yedeğini alın.

1. Paketi üretin (hazır zip'i kullanıyorsanız bu adımı atlayın):
   `dotnet publish src/ModernCVProject.Web -c Release -r win-x64 --self-contained false -o yayin`
2. Plesk'te boş bir MSSQL veritabanı ve kullanıcısı oluşturun. Kullanıcı tablo oluşturabilmeli (`db_owner`).
3. `appsettings.Production.ornek.json` dosyasının adını `appsettings.Production.json` yapın. Bağlantı bilgisini, panelin gizli adresini (`Admin:Path`, en az 12 karakter) ve en az 16 karakterlik rastgele bir `Setup:Key` yazın. Bu dosyayı kimseyle paylaşmayın.
4. `httpdocs` içindeki eski statik site dosyalarını silin, paketin içindekileri yükleyin.
5. Siteyi açın. İlk açılış, tabloları oluşturduğu için birkaç saniye sürebilir.
6. Gizli panel adresinizin sonuna `/kurulum` ekleyip yönetici hesabınızı oluşturun, sonra `Setup:Key` değerini boşaltıp uygulamayı yeniden başlatın.
7. `Smtp` bölümünde `iletisim@suphibayrak.com` kutusunun şifresini yazın (ayrıntılar aşağıda). E-posta istemiyorsanız `Host` alanını boşaltın: mesajlar yine panele düşer, yanıtlar yalnızca kaydedilir.
8. `Recaptcha` bölümüne iki anahtarı yazın (yukarıda anlatıldı).
9. `Assistant` bölümüne API anahtarını yazın (yukarıda anlatıldı).

### E-posta

Yeni mesaj bildirimi paneldeki **Site ayarları** sayfasında yazan adrese gider. Yeni veritabanında bu adres `iletisim@suphibayrak.com`. Daha önce oluşmuş bir veritabanında adresi panelden kendiniz değiştirin.

Örnek ayar dosyasındaki `Smtp` değerleri isimtescil desteğinin verdiği bilgilerdir: `smtp.suphibayrak.com`, port 587, kimlik doğrulama var, SSL/TLS yok.

Uygulama normalde yalnızca şifreli bağlantı kurar (587 STARTTLS, 465 SSL). isimtescil sunucusunda SSL/TLS olmadığı için örnek dosyada `DisableEncryption` açıktır. Bu durumda kutunun şifresi ve mesajlar ağda açık gider, bu yüzden:

- Bu ayarı yalnızca sunucudaki `appsettings.Production.json` dosyasında kullanın. Bilgisayarınızda, özellikle ortak bir Wi-Fi ağında açmayın.
- Kutuya başka hiçbir yerde kullanmadığınız bir şifre verin.
- Firma SSL/TLS'i açarsa değeri `false` yapıp uygulamayı yeniden başlatın.

Yayından sonra formdan bir mesaj gönderip kutuya bakın. E-posta gelmezse mesaj yine paneldedir. Nedeni `App_Data/logs` klasöründeki "E-posta gönderilemedi" satırının altında yazar:

- **`SslHandshakeException` veya `STARTTLS` desteklenmiyor:** `DisableEncryption` değeri `true` değil.
- **`AuthenticationException`:** Kullanıcı adı e-posta adresinin tamamı olmalı. Şifreyi de kontrol edin.
- **`SocketException` veya zaman aşımı:** `Host` ve `Port` değerlerini kontrol edin.

Kutuyu Gmail'e veya yurt dışındaki başka bir hizmete otomatik yönlendirmeyin. Yönlendirirseniz aydınlatma metni de değişmelidir.

Sorun olursa:

- **500.30:** `web.config` içinde `stdoutLogEnabled` değerini `true` yapın, `logs` klasörü oluşturun ve siteyi yeniden açın. Nedeni bu klasördeki dosyada yazar. Çoğu zaman bağlantı bilgisidir.
- **500.31 (çalışma zamanı bulunamadı):** 1. adımı `--self-contained true` ile tekrarlayın. Bu paket sunucuda .NET istemez, ama daha büyüktür.
- **Günlükler:** `App_Data/logs`. Klasöre yazma izni yoksa site çalışır, yalnızca günlük tutulmaz.

Sonraki güncellemelerde `appsettings.Production.json` dosyasını silmeyin.
