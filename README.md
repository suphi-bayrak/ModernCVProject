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

Testler: Visual Studio'da **Test Explorer** veya `dotnet test`. Her çalıştırma geçici bir veritabanı açar ve sonunda siler.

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
3. `appsettings.Production.ornek.json` dosyasının adını `appsettings.Production.json` yapın. Bağlantı bilgisini ve en az 16 karakterlik rastgele bir `Setup:Key` yazın. Bu dosyayı kimseyle paylaşmayın.
4. `httpdocs` içindeki eski statik site dosyalarını silin, paketin içindekileri yükleyin.
5. Siteyi açın. İlk açılış, tabloları oluşturduğu için birkaç saniye sürebilir.
6. `/admin/kurulum` adresinde yönetici hesabınızı oluşturun, sonra `Setup:Key` değerini boşaltıp uygulamayı yeniden başlatın.
7. Panelden e-posta göndermek isterseniz `Smtp` alanlarını doldurun. Boş kalırsa mesajlar yine panele düşer, yanıtlar yalnızca kaydedilir.

Sorun olursa:

- **500.30:** `web.config` içinde `stdoutLogEnabled` değerini `true` yapın, `logs` klasörü oluşturun ve siteyi yeniden açın. Nedeni bu klasördeki dosyada yazar. Çoğu zaman bağlantı bilgisidir.
- **500.31 (çalışma zamanı bulunamadı):** 1. adımı `--self-contained true` ile tekrarlayın. Bu paket sunucuda .NET istemez, ama daha büyüktür.
- **Günlükler:** `App_Data/logs`. Klasöre yazma izni yoksa site çalışır, yalnızca günlük tutulmaz.

Sonraki güncellemelerde `appsettings.Production.json` dosyasını silmeyin.
