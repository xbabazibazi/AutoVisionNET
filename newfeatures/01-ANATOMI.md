# Bir EVOX Özelliğinin Anatomisi

Referans uygulama: **"VIP Key'e Item At"** (`VIPKeyTransfer`). Aşağıdaki her katmanın
yanında o özellikteki gerçek karşılığı var.

## Önce karar: tetikleme tipi

Bu seçim, yazacağın dosya sayısını ikiye katlar ya da yarıya indirir.

### A) Workflow tipi — "sürekli bir görsel ara, bulunca şunu yap"

`WorkflowEngine` bir döngü içinde ekran taraması yapar, eşleşme olunca bir eylemi çağırır.

Örnek: `InventorySlotAlert`, `RepairArmors`, `SwapTomahawk`
Gereken ek dosyalar: **Workflow sınıfı + Task tanımı + WorkflowEngine kaydı + ActionCenter alanı**

### B) Sinyal tipi — "başka bir özellik bir şey fark edince devreye gir"

Kendi taraması yoktur. Başka bir özelliğin taraması statik bir olay yayınlar, bu
özellik ona abone olur.

Örnek: `VIPKeyTransfer` (tetikleyici: `InventoryFullSignal`)
Gereken ek dosyalar: **sinyal sınıfı (varsa yeniden kullan) + ana formda abonelik**

> ⚠️ Sinyal tipinin gizli bedeli: özellik, **tetikleyici servis açık değilse hiç
> çalışmaz** ve bunu operatöre kendisi söylemek zorundadır. Bkz. `03-TUZAKLAR.md` §1.

---

## Katmanlar

### 1. Ayar sınıfı — `SettingsManager/SettingsManager.ScreenCapture/<Ad>.cs`

`ScreenCaptureSettingsBase`'den türer. Üç şey zorunlu:
`Keys` dizisi, her anahtar için property, `GetDefaultValue(key)`.

```
protected override string[] Keys => new string[2] { "IsActive", "EmptySlotThreshold" };
```

> `Keys`'e eklemediğin anahtar DB'de **hiç oluşturulmaz** — `GetSetting` boş döner,
> varsayılan uygulanmaz.

**VIP Key:** `VIPKeyTransfer.cs` → `IsActive` (false), `EmptySlotThreshold` (3)

### 2. Ayar kaydı — `SettingsManager.ScreenCapture/ScreenCaptureSettings.cs`

Tek satır property ekle. Bu olmadan `Settings.Instance.ScreenCapture.<Ad>` yoktur.

```
public VIPKeyTransfer VIPKeyTransfer { get; set; } = new VIPKeyTransfer(dbManager);
```

### 3. Ekran alanları — `SettingsManager.ScreenCapture/RectanglesSettings.cs`

Operatörün fareyle çizeceği her dikdörtgen için **iki** iş:

1. `AreaNames` dizisine adı ekle — **dizi boyutunu da büyüt** (`new string[14]` → `new string[20]`).
2. `Get("Ad")` / `Set(value, "Ad")` yapan bir property yaz.

**VIP Key:** 6 alan — `VIPKeyBoxButton`, `VIPKeySourceGrid`, `VIPKeyBoxOpenConfirm`,
`VIPKeyBoxCloseButton`, `VIPKeyQuantityConfirm`, `VIPKeySlotsArea`

### 4. Alan çizme UI'ı — `UI2/UI2.ScreenCapture/SettingsForm.cs`

Her alan için **dört** dokunuş (hepsi aynı dosyada):

1. `private Label label<Ad>;` + `private Button button<Ad>;` alanları
2. `_areaDefinitions.Add(new AreaDefinition("Ad", button<Ad>, label<Ad>, "Türkçe etiket"))`
3. `InitializeComponent()` içinde: `new Label()` / `new Button()`, `pnlContainer.Controls.Add(...)`,
   `Location`/`Size`/`TabIndex`/`Text` atamaları
4. **Panel ve form boyutunu büyüt** — `pnlContainer.Size` ve `base.ClientSize`.
   Unutulursa yeni butonlar formun altında kalır, görünmez.

Satır yüksekliği: 29 px (buton y=419, 448, 477, ...). Buton x=20 (180 geniş), etiket x=220.

### 5. Şablon görselleri — `UI2/UI2.ScreenCapture/TemplateManagerForm.cs`

Görsel arama yapacaksan iki yere ekle:
- açıklama sözlüğü: `["Images/VIPKeyBoxOpen.jpg"] = "VIP Key Kutusu Açık"`
- `Slots` dizisi: `("VIPKey", "VIPKeyBoxOpenConfirm", "Images/VIPKeyBoxOpen.jpg")`

İlk alan **kategori** (panelde grup başlığı olur), ikincisi `TemplateResolver.Resolve`'a
verilecek **taskId**, üçüncüsü varsayılan yol.

> Paketle birlikte **görsel dosyası gönderilmez**. Operatör kendi istemcisinden
> yakalar. Yani kodun "şablon atanmamış" hâlini düzgün karşılamak zorunda (§ `03-TUZAKLAR.md` 4).

### 6. Eylem sınıfı — `Scanix4/Scanix4.Services.ActionCategories/<Ad>Actions.cs`

`BaseActions(inputUtils, logger)`'dan türer. Miras gelen kullanışlı üyeler:

| Üye | Ne yapar |
|---|---|
| `_inputUtils` | ham fare/klavye (protected) |
| `Logger` | logger (protected) |
| `MoveAndLeftClick(p)` / `MoveAndRightClick(p)` | tıkla, sonra (400,400)'e park et |
| `MoveAndLeftClickFast(p)` / `MoveAndRightClickFast(p)` | tıkla, park **etme** — sıkı döngüler için |
| `MoveSafeArea()` | imleci (400,400)'e çek |
| `MoveAndLeftButtonDown/Up` | sürükle-bırak |

Görsel arama: `new ImageSearchService(new SearchConfig { TemplatePath = TemplateResolver.Resolve(taskId, varsayilan), SearchArea = rect, Threshold = 0.9, UseColor = true, Mode = MatchMode.SingleMatch }, Logger)`
→ `using` ile kullan, **`IsUsable`'ı kontrol et**, `Search()` çağır.

### 7. Tetikleme

**A tipi (Workflow):**
- `Scanix4/Scanix4.Services.WorkFlows/<Ad>WorkFlow.cs` — `IWorkflow`: `WorkflowId`, `IsActive`, `Steps`
- `Scanix4/Scanix4.Services.TaskCategories/<X>Tasks.cs` — `SearchTask` ekle (`TaskId` = step adı)
- `Scanix4/Scanix4/WorkflowEngine.cs` — `_workflowTypes` sözlüğüne `{ "Ad", typeof(<Ad>WorkFlow) }`
- `Scanix4/Scanix4.Services/ActionCenter.cs` — eylem sınıfın için `public readonly` alan

**B tipi (Sinyal):**
- `Scanix4/Scanix4.Services/<Ad>Signal.cs` — `public static event Action? Raised;` + `Raise()`
- yayınlayan tarafta `XxxSignal.Raise()`
- `ScreenCaptureMainForm` ctor'unda `XxxSignal.Raised += OnXxx;` ve işi `Task.Run` ile yürüt

### 8. Panel kontrolü — `UI2/UI2.ScreenCapture.UserControls/<Ad>.cs`

`UserControl, IServiceControl`. **Constructor imzası `(WorkflowEngine)` olmak zorunda** —
ana form kontrolü reflection ile bu imzaya göre yaratır, uymazsa sadece bir uyarı loglanır
ve kontrol hiç görünmez.

`IServiceControl`: `bool IsActive { get; }` ve `void SaveSettings()`.

Workflow tipi değilsen `_workflowEngine`'i saklayıp kullanma — sadece ayarı kalıcı yap.

### 9. Panele kayıt — `UI2/UI2.ScreenCapture/ScreenCaptureMainForm.cs` → `InitializeServices()`

```
new { Type = typeof(VIPKeyTransfer), DisplayName = "VIP Key'e Item At", ServiceName = "VIPKeyTransfer" },
```

`ServiceName`, A tipinde `WorkflowEngine._workflowTypes` anahtarıyla **birebir aynı**
olmalıdır. B tipinde sadece bir etikettir.

---

## Özet tablo — VIP Key'in dokunduğu dosyalar

| # | Katman | Dosya |
|---|---|---|
| 1 | Ayar sınıfı | `SettingsManager.ScreenCapture/VIPKeyTransfer.cs` |
| 2 | Ayar kaydı | `SettingsManager.ScreenCapture/ScreenCaptureSettings.cs` |
| 3 | Ekran alanları | `SettingsManager.ScreenCapture/RectanglesSettings.cs` |
| 4 | Alan çizme UI | `UI2.ScreenCapture/SettingsForm.cs` |
| 5 | Şablonlar | `UI2.ScreenCapture/TemplateManagerForm.cs` |
| 6 | Eylem | `Scanix4.Services.ActionCategories/VIPKeyActions.cs` |
| 7 | Tetik (B tipi) | `Scanix4.Services/InventoryFullSignal.cs` + `InventortyActions.cs` |
| 8 | Panel kontrolü | `UI2.ScreenCapture.UserControls/VIPKeyTransfer.cs` |
| 9 | Panele kayıt | `UI2.ScreenCapture/ScreenCaptureMainForm.cs` |
| + | Attack duraklatma | `UI2.Interfaces/IAttack.cs` + `UI2.Services/AttackService.cs` |
