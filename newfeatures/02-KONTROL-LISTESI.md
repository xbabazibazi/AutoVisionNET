# Yeni Özellik Kontrol Listesi

Bu dosyayı özellik başına kopyala (`02-KONTROL-LISTESI-<ÖzellikAdı>.md`) ve işaretleyerek ilerle.
Sağ sütun, adım atlanırsa ortaya çıkacak **belirtiyi** söyler — çünkü hata mesajı sebebi söylemez.

## 0 — Karar

- [ ] Tetikleme tipi: **A) Workflow** / **B) Sinyal** (bkz. `01-ANATOMI.md`)
- [ ] Özellik, oyuna **fiziksel girdi** gönderiyor mu? (tık/tuş) → evetse attack duraklatma ve
      tarama bastırma gerekir
- [ ] Özellik **envanter bölgesini kapatan** bir pencere açıyor mu? → evetse `InventoryScanSuppressor`

## 1 — Ayar katmanı

- [ ] `SettingsManager.ScreenCapture/<Ad>.cs` yazıldı | yoksa: ayar hiç yok
- [ ] `Keys` dizisine **her** anahtar eklendi | eksikse: o anahtar DB'de oluşmaz, varsayılan uygulanmaz
- [ ] `GetDefaultValue` her anahtarı karşılıyor | eksikse: açılışta `ArgumentException`
- [ ] `ScreenCaptureSettings.cs`'e property eklendi | yoksa: derlenmez

## 2 — Ekran alanları (görsel arama / sabit koordinat varsa)

- [ ] `RectanglesSettings.AreaNames`'e ad eklendi
- [ ] **`AreaNames` dizi boyutu büyütüldü** | unutulursa: derleme hatası (iyi senaryo)
- [ ] Her alan için `Get`/`Set` property'si yazıldı
- [ ] `SettingsForm.cs`: Label + Button alanları tanımlandı
- [ ] `SettingsForm.cs`: `_areaDefinitions.Add(...)` yapıldı | yoksa: buton çizim moduna girmez
- [ ] `SettingsForm.cs`: `InitializeComponent`'te `new`, `Controls.Add`, `Location`, `Size`, `Text`
- [ ] **`pnlContainer.Size` ve `base.ClientSize` büyütüldü** | unutulursa: butonlar görünmez

## 3 — Şablon görselleri (görsel arama varsa)

- [ ] `TemplateManagerForm`: açıklama sözlüğüne eklendi
- [ ] `TemplateManagerForm`: `Slots` dizisine `(Kategori, TaskId, VarsayılanYol)` eklendi
- [ ] Kod, **şablon atanmamış** hâlini `IsUsable` ile karşılıyor | yoksa: sessiz yanlış davranış
- [ ] "Atanmamış" durumu **LogInformation** ile raporlanıyor (LogDebug varsayılan seviyede görünmez)

## 4 — Eylem

- [ ] `Scanix4.Services.ActionCategories/<Ad>Actions.cs`, `BaseActions`'tan türüyor
- [ ] Her ekran alanı kullanılmadan önce `Width <= 0 || Height <= 0` ile doğrulanıyor
- [ ] Döngü içindeki tıklamalar `...Fast` varyantını kullanıyor (gereksiz (400,400) parkı yok)
- [ ] `ImageSearchService` `using` ile dispose ediliyor
- [ ] `CancellationToken` döngünün her turunda kontrol ediliyor
- [ ] Kör `Task.Delay` yerine **görsel teyit** kullanılıyor (pencere açıldı mı?)
- [ ] Teyit alınamazsa **durur**, tahmin yürütmez

## 5 — Tetikleme

### A tipi (Workflow)
- [ ] `<Ad>WorkFlow.cs` yazıldı (`IWorkflow`)
- [ ] `<X>Tasks.cs`'e `SearchTask` eklendi, `TaskId` = step adı
- [ ] `WorkflowEngine._workflowTypes`'a eklendi | yoksa: `StartAsync` sessizce hiçbir şey yapmaz
- [ ] `ActionCenter`'a eylem sınıfı alanı eklendi
- [ ] Sayım gerekiyorsa `Mode = MatchMode.CountMatches` + gerekiyorsa `ReportZeroCount = true`

### B tipi (Sinyal)
- [ ] Sinyal sınıfı var / mevcut biri yeniden kullanıldı
- [ ] Yayınlayan taraf `Raise()` çağırıyor
- [ ] `ScreenCaptureMainForm` ctor'unda abone olundu
- [ ] İş `Task.Run` ile UI thread'i dışında yürüyor
- [ ] **Eşzamanlılık kilidi** var (`_isXxxRunning`)
- [ ] **Cooldown** var | yoksa: başarısız deneme her tarama turunda tekrarlanır → sonsuz tıklama
- [ ] Panel kontrolü, **tetikleyici servis kapalıysa** operatörü uyarıyor

## 6 — Yan etkiler

- [ ] Fiziksel girdi gönderiyorsa: `Attack.SuspendForItemTransfer()` / `ResumeAfterItemTransfer()`
- [ ] `Resume`, operatörün/Genie'nin gerçek niyetini bozmuyor (kapatılmışsa geri açmıyor)
- [ ] Envanteri kapatıyorsa: `InventoryScanSuppressor.SuppressFor(...)` — başta **ve döngü içinde** yenileniyor
- [ ] `AppClient.SendCommandAsync` çağrıları `try/catch` içinde | yoksa: bağlı değilken workflow ölür

## 7 — Panel

- [ ] `UI2.ScreenCapture.UserControls/<Ad>.cs`, `UserControl, IServiceControl`
- [ ] **Constructor imzası tam olarak `(WorkflowEngine)`** | değilse: kontrol hiç görünmez, sadece log
- [ ] `ScreenCaptureMainForm.InitializeServices()`'e eklendi
- [ ] A tipinde `ServiceName` == `_workflowTypes` anahtarı

## 8 — Kapanış

- [ ] `dotnet build EVOX.slnx` → **0 hata**
- [ ] Gerçek istemcide denendi (şablonlar yakalandı, alanlar çizildi)
- [ ] Yeni öğrenilen tuzak `03-TUZAKLAR.md`'ye eklendi
- [ ] Sürüm numarası yükseltildi (**AssemblyVersion ile sürüm işaretçisi eşleşmeli** —
      eşleşmezse otomatik güncelleme sessizce ölür)
