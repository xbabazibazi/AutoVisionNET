# Tuzaklar — Bedeli Ödenmiş Dersler

Her madde gerçek bir hatadan çıktı. Yeni bir tane öğrenirsen **buraya ekle**.

---

## 1. Sinyal tipi özellik, tetikleyicisi kapalıyken sessizce ölür

**Nerede çıktı:** VIP Key'e Item At

`VIPKeyTransfer`, `InventortyActions.OnInventorySlotAlert` içinden tetikleniyor. O metot da
yalnızca **"Envanter Yuvası Uyarısı" servisi açıkken** çalışıyor. Operatör VIP Key'i açıp
uyarı servisini kapalı bırakırsa:

- panel "● Active" der,
- hiçbir şey olmaz,
- **tek bir log satırı bile yazılmaz** — çünkü tetikleyen kod yoluna hiç girilmez.

**Çözüm:** Panel kontrolü bağımlılığı **durum satırında** göstersin, sadece logda değil —
operatör önce oraya bakar. Ayrıca kutucuk işaretlenirken `LogWarning` bas.

```csharp
private static bool IsTriggerSourceActive()
    => Settings.Instance.ScreenCapture.InventorySlotAlert.IsActive;
```

Durum satırı üç hâllidir: `Inactive` / `Active` / `Active — "…" kapalı, tetiklenmez!`.
`VisibleChanged`'e de bağla, yoksa başka panelden tetikleyici kapatılınca etiket bayatlar.

---

## 2. Cooldown'suz sinyal = sonsuz tıklama döngüsü

**Nerede çıktı:** VIP Key'e Item At

`TransferToVIPKeyAsync`, kutunun açıldığını teyit edemezse hemen `return` ediyor. Ama
tetikleyen envanter okuması **değişmediği** için sinyal bir sonraki tarama turunda yine
geliyor; `_isVipKeyTransferRunning` o an `false` olduğundan tetikleme geçiyor. Sonuç:
kutu butonuna saniyede bir tıklayan sonsuz bir döngü.

> Eşzamanlılık kilidi (`_isXxxRunning`) **tekrarı engellemez**, sadece üst üste binmeyi engeller.
> İkisi ayrı problem, ayrı çözüm ister.

**Çözüm:** Denemenin **bitişinden** sayan bir bekleme penceresi.

```csharp
private static readonly TimeSpan VipKeyTransferCooldown = TimeSpan.FromSeconds(60.0);
private DateTime _lastVipKeyTransferUtc = DateTime.MinValue;
// ...
finally { _lastVipKeyTransferUtc = DateTime.UtcNow; _isVipKeyTransferRunning = false; }
```

Başlangıçtan değil bitişten sayılır — uzun süren bir iş kendi fren süresini yemesin diye.
Başarılı yolda zaten çanta boşaldığı için eşik aşılmaz; pencere pratikte yalnızca hata yolunu frenler.

---

## 3. Envanterin üstünü kapatan her pencere, taramayı zehirler

**Nerede çıktı:** önce tamir diyaloğu (bu yüzden `InventoryScanSuppressor` yazıldı), sonra VIP Key kutusu

Envanter bölgesinin üstüne bir pencere gelince boş-slot sayımı **pencereyi sayar, çantayı değil**.
Bu sadece yanlış alarm değil: `InventortyActions`'ın debounce durumunu
(`_consecutiveZeroReadings`, `_lastNonZeroValue`) da kirletir — yani "bu 0 gerçek mi?"
mantığının dayandığı veriyi bozar.

**Çözüm:** `InventoryScanSuppressor.SuppressFor(TimeSpan)`.

Önemli detay — **kısa pencere, döngü içinde yenilenir**:

```csharp
private static readonly TimeSpan ScanSuppressionWindow = TimeSpan.FromSeconds(10.0);
// işin başında bir kez, sonra her slot turunda tekrar, en sonda bir kez daha
InventoryScanSuppressor.SuppressFor(ScanSuppressionWindow);
```

`SuppressFor` mevcut bir pencereyi **asla kısaltmaz**. Yenileme sayesinde iş ne kadar
sürerse sürsün kapsanır; iş ortada ölürse (exception, cancel) bastırma birkaç saniyede
kendiliğinden kalkar. Tek bir uzun pencere bunu yapamaz — ya yetmez ya da uyarıyı
gereksiz yere uzun süre kör eder.

---

## 4. Atanmamış şablon ile "eşleşme yok" aynı şeye benzer

**Nerede çıktı:** VIP Key — boş slot sayımı ve kutu-açık teyidi

Paketle **hiçbir VIPKey görseli gönderilmiyor**; operatör kendi istemcisinden yakalıyor.
Yani taze kurulumda en olası hâl "şablon yok". `GetSafeResult()` bu durumda `0` döner —
"kullanılabilir değil" ile "gerçekten 0 boş slot" ayırt edilemez. İkincisi "kasa dolu"
demek, birincisi değil.

**Çözüm:** Aramadan önce `IsUsable` kontrol et, ayrı mesaj bas.

```csharp
using ImageSearchService svc = new ImageSearchService(cfg, Logger);
if (!svc.IsUsable)
{
    Logger.LogInformation("… şablonu atanmamış veya dosyası bulunamadı - kontrol atlanıyor.");
    return;
}
```

**Log seviyesi önemli:** varsayılan seviye Info'dur. `LogDebug` ile yazarsan operatör
hiçbir şey görmez ve "atanmamış", "yanlış alan", "gerçekten yoktu" hâlleri birbirinin aynısı olur.

---

## 5. `AppClient.SendCommandAsync` bağlı değilken **senkron** fırlatır

**Nerede çıktı:** Envanter uyarısı — workflow kalıcı olarak ölmüştü

Adı `Async` ama bağlantı yokken `await`'e varmadan, senkron olarak exception atar.
Yakalanmazsa workflow döngüsünden kaçar ve **o workflow bir daha hiç çalışmaz**.

**Çözüm:** Her çağrıyı `try/catch` ile sar, uyarı logla, akışa devam et.

---

## 6. Kör gecikme yerine görsel teyit; teyit yoksa **dur**

**Nerede çıktı:** VIP Key kutusunun açılması

"Tıkla, 1 sn bekle, 21 slota sağ tıkla" demek, kutu açılmadıysa **oyun dünyasına 21 sağ
tık atmak** demektir. Ne olacağı belirsiz.

**Çözüm:** Tıkla → "açık" görselini poll et → teyit gelmezse **dur ve logla**.

Kritik nokta: teyit gelmediğinde **tekrar tıklama**. Gerçek durum bilinmiyor; ikinci tık,
açık bir kutuyu kapatma ihtimali kadar kapalı birini açma ihtimali taşır. Operatöre bırak.

---

## 7. Aynı okuma, iki özellik, iki farklı Genie katılığı

**Nerede çıktı:** Envanter uyarısı vs. VIP Key

İkisi de aynı debounce'lu ölçümü paylaşıyor ama Genie şartları kasten **farklı**:

| | Genie KAPALI doğrulandı | Genie durumu BİLİNMİYOR | Genie AÇIK doğrulandı |
|---|---|---|---|
| Telegram/301 uyarısı | engelle | **izin ver** | izin ver |
| VIP Key transferi | engelle | **engelle** | izin ver |

Gerekçe: uyarı sadece bir bildirim — yanlış olursa maliyeti düşük. VIP Key ise envantere
fiziksel sağ tık dizisi uyguluyor. "Genie İkonu alanı hiç çizilmemiş" hâlinde ilki çalışmalı,
ikincisi çalışmamalı.

**Ders:** Aynı ölçümü paylaşan iki özellik, aynı güvenlik eşiğini paylaşmak zorunda değildir.
Eşiği, **yanlış tetiklemenin maliyetine** göre seç.

---

## 8. Sıkı döngülerde `MoveSafeArea()` bedava değil

**Nerede çıktı:** VIP Key — 21 slotluk sağ tık süpürmesi

`MoveAndRightClick`, her tıktan sonra imleci (400,400)'e park ediyor. 21 slot için bu,
21 gereksiz fare hareketi + 21 × 250 ms. Parkın amacı, imlecin bir şeyin üstünde kalıp
tooltip/hover tetiklemesini önlemek — ama hedefleri sabit ve birbirinden bağımsız bir
dizide korunacak bir şey yok.

**Çözüm:** `MoveAndRightClickFast` / `MoveAndLeftClickFast` (park yok). Döngü bitince
normal varyantla kapat.

---

## 9. Sürüm işaretçisi ↔ AssemblyVersion

Sürüm işaretçisi `AssemblyVersion` ile eşleşmezse **otomatik güncelleme sessizce ölür**.
Paketleme betiği yok — elle yapılıyor, yani elle doğrulanmalı.

---

## 10. Teşhis amaçlı derlemeler üretime gönderilmez

`1.3.73` sürümünde eşleşme başarısızlığını görünür kılmak için eklenen teşhis kodu
üretimde uygulamayı bozdu; `1.3.72`'ye dönülerek düzeldi. Commit `97636c3` hâlâ `master`'da
(ardından `46cca03` ile revert edildi).

**Ders:** "Sadece daha fazla log" diye düşünülen değişiklik de davranışı değiştirebilir.
Teşhis derlemesini ayrı bir dalda tut, sürüm numarası yükseltip dağıtma.

---

## 11. Devam eden bir işlem, hiç başlamamış bir işlemle aynı görünür

**Nerede çıktı:** Genie başlatma

Genie'nin butonuna basıldığında Genie **hemen açılmıyor — açılması 60 saniye sürüyor.** O 60
saniye boyunca durum ikonu henüz yok, yani tarama "Genie kapalı" diyor. Ekranda **üç** durum var,
görüntüden ayırt edilebilen **iki** tane:

| Gerçek durum | Durum ikonu | Ayırt edilebilir mi |
|---|---|---|
| Genie açık | var | ✅ |
| Genie kapalı, hiç başlatılmamış | yok | ✅ |
| Genie **açılıyor** (tıklandı, 60 sn sürüyor) | yok | ❌ |

Üçüncü satır sadece gürültü değil, **özelliği tamamen çalışmaz kılıyor**: buton aç/kapa olduğu için
açılış sürerken atılan ikinci tıklama açılışı *yeniden denemez*, **iptal eder**. IceResist zinciri
~2,3 sn'de bir uğradığı için Genie sürekli başlatılıp iptal ediliyor ve hiç açılmıyor.

**Ders:** Bir eylemi tetiklemeden önce "bu eylem zaten yürüyor olabilir mi?" diye sor. Görsel
tarama sana **durumu** söyler, **devam eden işlemi** söylemez — işlem bitene kadar ekran, işlem
hiç başlamamış gibi görünür. Tetikleyici idempotent değilse (burada toggle) bu fark yıkıcıdır.

**Düzeltme:** `StartGenie.StartupSeconds` (varsayılan 60, 0 = kapalı). Tıklamadan sonra bu süre
(artı algılama payı) boyunca tekrar tıklanmaz.

### İki yanlış teşhis — ikisi de mantıklı görünüyordu

Bu maddeye iki kez yanlış cevap verildi, ikisi de kaydedilmeye değer:

**1. "Dedektör zayıf, eşiği sıkalım."** `StartGenie` görevi gri tonlama + varsayılan 0.8 eşikle
arıyor; "demek ki soluk butonu da eşleştiriyor" diye düşünüldü. Yanlıştı — ortada soluk buton yok.
Ve bu teşhis tam da `GenieTasks.cs`'de kayıtlı tuzağa götürüyordu: 0.9997 eşiği bir zamanlar hiç
eşleşmemiş ve **Genie başlatma bağlantısı tamamen sessizce ölmüştü.**

> **Kural:** Eşiği veya `UseColor`'ı sıkmadan önce, ayırt etmeye çalıştığın farkın ekranda
> *gerçekten var olduğunu* doğrula. Yoksa çalışan bir dedektörü, olmayan bir fark uğruna bozarsın.

**2. "Sunucu kilidi var, beklemek gerek."** Bir süre "Genie durunca 60 sn yeniden açılamıyor"
sanıldı. Bu da mantıklıydı ve **sayacı yanlış olaya bağlattı** — bkz. madde 12.

---

## 12. Sayacı, sürecin gerçekten başladığı olaya bağla

**Nerede çıktı:** Genie açılma beklemesi (madde 11'in düzeltmesi)

Aynı "60 saniye bekle" cümlesi, neye bağlandığına göre üç farklı davranış üretti:

| Çapa | Genie t=0'da durdu, zincir t=1'de koştu | Sonuç |
|---|---|---|
| Hiçbiri (ilk hâl) | t=1, t=3.3, t=5.6… tıklar | Açılış sürekli iptal, Genie **hiç açılmaz** |
| **Durma** anına (yanlış) | t=60'a kadar beklemez, t=60'ta tıklar | Genie t=**120**'de açılır — süre ikiye katlandı |
| **Tıklama** anına (doğru) | t=1'de tıklar, t=66'ya kadar susar | Genie t=**61**'de açılır |

Doğru çapa, süreci **başlatan** olay. Burada o olay bizim tıklamamız: 60 saniyeyi başlatan şey
Genie'nin durması değil, butona basılması.

> Ara durakta sayaç durma anına bağlanmıştı ve bu *daha doğru* görünüyordu ("kısıtı kendi
> denememize değil gerçek olaya bağladık"). Doğru olay yanlış seçilince, daha prensipli görünen
> seçim daha kötü davrandı. Prensip "kendi denemene bağlama" değil; **"süreci fiilen başlatan
> olaya bağla"**.

**Üç incelik:**

1. **Algılama payı bırak.** Genie t=60'ta açılsa bile biz t=60'ta bilmiyoruz: `GenieStatus`
   eşleşmezken 3 sn'de bir bakıyor ve onaylamak için 2 ardışık eşleşme istiyor. Tam t=60'ta
   yapılan bir deneme, "açıldı" ile "açıldığını gördük" arasındaki boşluğa iptal eden bir tıklama
   düşürebilir. Bu yüzden ayar oyunun gerçeğini (60) tutuyor, pay kodda ayrı bir sabit
   (`StatusConfirmMargin = 5 sn`). Sunucu 90'a çıkarsa operatör 90 yazar, pay kendiliğinden doğru kalır.

2. **"Açıldı mı?" denetimini ayrıca yazma.** `GenieStatus` taraması zaten sürekli bakıyor ve
   `IsActive` kontrolü, Genie açılır açılmaz tekrarı kısa devre yaptırıyor. Yapılacak tek şey
   **araya girmemek**.

3. **Tek karelik yanlış okumaya karşı küçük bir eşik.** `GenieTasks` tek ıskalamada "durdu" diyor
   (bilinçli — gecikmeli durdurma attack makrosunu boşa sallatıyor). İkonun bir kare kapanması da
   "kapandı" okunuyor ve o kareye göre atılan tıklama **çalışan Genie'yi kapatıyor**. Bu yüzden
   `MinOffBeforeClick = 2 sn`: kapalı okuması bir an tutmadan tıklanmıyor. Genie zaten bir dakikada
   açıldığı için 2 saniyenin gerçek bir maliyeti yok.

---

## 13. Tek atışlık iş akışı, sonucu gecikmeli bir eylemde sessizce kaybolur

**Nerede çıktı:** Uzaktan "Genie Aç" komutu (`SnapNetStartGenieWorkFlow`)

```
Steps["StartGenie"] = new WorkflowTransition("StartGenie")
{
    NextStepOnMatch = null,      // ← biter
    NextStepOnNotMatch = null
};
```

Bir kez tıklar, iş akışı sonlanır. Sonuç 60 saniye sonra belli olduğu için iş akışı sonucu **hiç
görmez**: açıldı mı, iptal mi oldu, tıklama atlandı mı — hiçbiri kayda geçmez. Panelde komut
yutulmuş gibi görünür.

**Çözüm (asgari):** Tıklama anında, varsayılan Info seviyesinde, *beklentiyi* yaz:

> "Genie başlatma tıklaması gönderildi. Açılması ~60 sn sürer; açılmazsa 65 sn sonra tekrar
> denenecek."

ve tıklama atlandığında Debug'da sebebini yaz:

> "...25 sn önce tıklandı ve Genie'nin açılması 65 sn sürüyor - şimdi tıklamak açılışı iptal ederdi."

Tıklama başına tek satır — kapısız hâlin ürettiği dakikada ~25 satır değil. Operatör "komut gitti,
açılmasını bekliyor" ile "komut hiç gitmedi"yi ayırt edebiliyor.

**Ders:** Sonucu anında belli olmayan bir eylemi tetikleyen tek atışlık bir komut, **ne beklediğini
söylemek zorunda**. Aksi hâlde sessiz başarı ile sessiz başarısızlık aynı görünür — ve sessiz
başarısızlık, hatalı başarısızlıktan pahalıdır.

---

## 14. ToolStrip, sığmayan öğeyi sessizce yutar

**Nerede çıktı:** `Form1`'in araç çubuğundaki "↻ Uygula" butonu

`ToolStrip.CanOverflow` varsayılan olarak **true**. Öğeler çubuğa sığmazsa hata vermez, uyarmaz,
kırpmaz — sığmayanı `»` taşma menüsüne atar. Görünürde olan tek şey butonun **yok olmasıdır**.

Ölçüm (`Form1.cs`, Segoe UI 8pt, 96 DPI, net48 ve net8 aynı):

```
Taşı 30 │ Kapat 40 │ ─ │ Menü ▼ 62 │ ─ │ Araçlar ▼ 67 │ ─ │ ↻ Uygula 83  = 300 px
ClientSize 240 px  →  kullanılabilir 239 px  →  "↻ Uygula" Placement = Overflow
```

`ClientSize = 240x67` ilk commit'ten beri hiç değişmemiş; Uygula butonu sonradan eklenmiş
(`e334fb4`) ve çubuk genişletilmemiş. Asıl ders burada: ardından gelen **iki commit** butonun
görünümünü düzeltmeye çalışmış (`62bc699` "yazısını okunur yap", `72b49cd` "belirgin bir zemin
rengi ver") — yani iki kez, çubukta hiç görünmeyen bir butonun rengiyle uğraşılmış.

**Ders:**

1. Bir WinForms konteynerine öğe eklerken **genişlik bütçesini kontrol et**. ToolStrip, FlowLayoutPanel
   ve TableLayoutPanel sığmayanı sessizce saklar ya da sarar; derleyici bunu söylemez.
2. Bir kontrolün *görünümünü* ikinci kez düzeltiyorsan, önce **gerçekten görünüp görünmediğini**
   doğrula. İkinci kozmetik düzeltme, yanlış yere bakıyor olabileceğinin işaretidir.
3. Tahminle değil **ölçerek** karar ver. `ToolStripItem.Placement` (`Main` / `Overflow`) sorunun
   cevabını doğrudan verir; designer'daki `Size` değerleri `AutoSize = true` iken zaten yok sayılır,
   onlara bakmak yanıltır.

**Düzeltme:** Çubuk 240 → 290 px (276 px'lik ihtiyaca ~13 px pay). Ayrıca `"Menü ▼"` → `"Menü"`:
`ToolStripDropDownButton` zaten kendi okunu çiziyor (`ShowDropDownArrow` varsayılan true), yani
ekranda iki ok yan yanaydı — temizlemek hem tekrarı sildi hem 24 px kazandırdı.

`Form1_Shown`'a nöbetçi kontrol eklendi: herhangi bir öğe taşmaya düşerse artık `LogWarning`
basıyor. Yerleşim ancak pencere gösterildikten sonra kesinleştiği için kontrol orada.

---

## 15. Bir kontrolü ödünç alırsan, kabı kapanmadan önce geri ver

**Nerede çıktı:** Yeni kabuğun sayfalarına gerçek `UserControl`'lerin yerleştirilmesi

Yeni kabuk, mevcut servis ve makro panellerini **yeniden üretmiyor, ödünç alıyor** — WinForms'ta
bir kontrolün tek parent'ı olur, `Controls.Add` onu taşır. Yeniden üretmek aynı ayara bağlı iki
kopya demek olurdu: kontroller ayarı yalnızca kurucuda okuduğu için biri değiştiğinde diğeri eski
halinde kalırdı.

Ama ödünç almanın görünmeyen bir bedeli var: **`Form.Close()` formu dispose eder ve dispose
çocuk kontrolleri de yok eder.** Yani kabuğu bir kez açıp kapatmak, bütün gerçek panelleri kalıcı
olarak imha ederdi. Eski pencereler bir daha açılmaz, `ObjectDisposedException` atardı — ve bu
ancak kabuk kapatıldıktan *sonra*, başka bir pencere açılırken ortaya çıkardı.

**Doğrulama** (izole koşum takımı, `--lifecycle`):

```
1) Sökmeden kapat   -> kontrol dispose oldu mu? EVET (tehlike gerçek)
2) Sökerek kapat    -> kontrol dispose oldu mu? hayır (düzeltme çalışıyor)
```

**Çözüm:** Ödünç verilen kontroller listede tutuluyor ve **`FormClosing`**'de sökülüyor:

```csharp
shell.FormClosing += delegate { ReturnBorrowedControls(); };   // dispose'dan ÖNCE
shell.FormClosed  += delegate { ReclaimLegacyControls();  };   // sahibine geri koy
```

`FormClosing` ile `FormClosed` arasındaki fark burada her şeyi belirliyor: `FormClosed` dispose'dan
**sonra** çalışıyor, orada kurtarmak için çok geç.

**Ders:** Bir kontrolü başka bir kabın içine taşıdığında, o kabın ömrü artık kontrolün de ömrüdür.
Sahipliğin kimde kaldığına karar ver ve kap kapanmadan önce geri ver. Bu hata derlenirken
görünmez, açılışta görünmez, yalnızca "kabuğu kapat, sonra eski pencereyi aç" sırasında ortaya
çıkar — yani test edilmesi en az akla gelen yolda.

---

## 16. Ölçüyü etkileyen şeyi ölçüme bağlama — geri besleme döngüsü kurarsın

**Nerede çıktı:** Temalı kaydırma konteyneri (`ShellScrollPanel`)

Kaydırma çubuğu yalnızca içerik taştığında görünmeli; görününce de içeriğin daralması gerekiyor
ki sağ kenarı çubuğun altında kalmasın. Masum görünen bu iki cümle bir döngü:

```
genişlik → içeriğin yüksekliği → çubuk gerekli mi → genişlik → ...
```

Döngü sessizce patlamadı, **bir sütunu tamamen boş bıraktı**. Ölçüm dökümü:

```
FlowLayoutPanel Height=0   min={Width=420}  max={Width=430}   ← tutarsız
```

`MaximumSize`'ı yazmak layout tetikliyor, layout `LayoutContent`'e yeniden giriyor, `MinimumSize`
bu kez farklı bir genişlikle yazılıyor. İki ölçü birbirini kovalayınca panel sıfır yüksekliğe
çöküyor ve bir daha toparlanmıyor (çünkü "zaten doğru" diye erken dönülüyor).

**Denenen ve tutmayan ara çözümler** — üçü de makuldü:

| Deneme | Neden tutmadı |
|---|---|
| Min/Max'i tek turda yaz + yeniden giriş kilidi | Tutarsızlık bitti ama sağ sütun hâlâ 0 |
| `GetPreferredSize(new Size(width, 0))` | `FlowLayoutPanel` akış yönüne göre farklı yorumluyor: gerçek 363 px'ken **108** döndü |
| Çocukların alt kenarını elle topla | `child.Visible` **etkin** görünürlüğü döndürüyor; form henüz gösterilmediği için hepsi `false`, toplam 0 |

**Kök sebep iki katmanlıydı.** Biri: `AutoSize`'ı çocuğa **ebeveynin** layout motoru uygular ve
konteyner düz bir `Control`'dü — taban `Panel` yapılınca bu kısım düzeldi. Diğeri: döngünün
kendisi.

**Çözüm:** Döngüyü kes — **çubuk yeri her zaman ayrılıyor**, görünsün görünmesin. Genişlik artık
tek yönlü bir fonksiyon, yüksekliğe hiç bakmıyor. 10 pikselin bedeli bu kovalamacadan ucuz; üstelik
çubuk çıkıp kaybolurken içerik yeniden akmıyor.

**Ders:** Bir ölçüyü, o ölçünün etkilediği bir şeye bağlama. Bağlamak zorundaysan döngüyü bir
yerden sabitle — koşullu olanı koşulsuz yap. "Yalnızca gerektiğinde ayır" optimizasyonu burada
kazandıracağı 10 pikselin çok üstünde maliyet çıkardı.

**Yan ders:** `child.Visible` ebeveyn zincirini de hesaba katar. "Bu kontrol gizli mi" diye
sorarken aslında "bu kontrol ve bütün ataları görünür mü" diye sormuş oluyorsun — form
gösterilmeden önce cevap her zaman `false`.

> ⚠️ Bu yan ders **aynı oturumda üç kez** ısırdı ve üçünde de farklı kılıkta geldi:
> 1. Kaydırıcıda çocukların alt kenarını toplarken — toplam 0 çıktı.
> 2. `ShellFormHost`'ta "görünür olan başlık öğelerini gizle" filtresi hiçbir şeyi gizlemedi.
> 3. O düzeltmenin **testinde** — `Release` sonrası `chrome.Visible` okundu, form gizli olduğu
>    için `false` döndü ve doğru çalışan kod başarısız raporlandı.
>
> Üçüncüsü en sinsisi: hata koda değil **ölçüme** girdi. Bir doğrulama `Visible` okuyorsa,
> önce ölçtüğü şeyin gerçekten ekranda olduğundan emin ol.


---

## 17. Bir `Form`'u başka bir kabın içine gömmek, onu kendi başına açılamaz hale getirir

**Nerede çıktı:** Alanlar, Şablonlar, Durum, Loglar ve Client sekmelerinin kabuğa taşınması

Servis ve makro panelleri `UserControl` olduğu için doğrudan taşınabiliyordu. Bu beşi ise tam
birer `Form`. İçlerinden yalnızca içerik panelini çekmek denenebilirdi ama beşi de farklı
kurulmuş — `ClientForm`'un tek bir içerik kabı bile yok, beş kardeş panel var. Formun tamamını
gömmek hem uniform hem de her pencerenin iç yapısını bilmeyi gerektirmiyor:

```csharp
form.Hide();                 // önce gizle: görünür bir pencere TopLevel'dan çıkarılamıyor
form.TopLevel = false;
form.Dock = DockStyle.Fill;
host.Controls.Add(form);
form.Show();
```

**Bedeli:** `TopLevel = false` kalmış bir forma `Show()` demek çalışmaz. Yani kabuk kapandıktan
sonra pencere geri verilmezse, çubuktaki Menü'den "Loglar" dendiğinde **hiçbir şey olmaz** —
hata da yok, log da yok. [[14]]'teki sessiz kayboluşun aynısı.

**Üç şey birlikte gerekiyor:**

1. **Geri verme** (`Release`): `Hide()` → kaptan çıkar → `Dock` ve `TopLevel` eski haline.
   Sıra önemli; görünürken `TopLevel` değiştirilemiyor.
2. **Başlık öğelerini gizle.** Kabuk sekmede zaten başlığı gösteriyor, ayrıca bu pencerelerin
   kendi "gizle/kapat" düğmeleri gömülüyken sekmeyi boşaltmaktan başka işe yaramaz — yani
   sadece gereksiz değil, zararlı.
3. **Küçültmede kabuğu gizleme, kapat.** Gizlenen bir kabukta pencereler gömülü kalıyor ve
   Menü'den açılamıyorlar. Kapatmak her şeyi serbest bırakıyor; kabuk zaten ucuza yeniden
   kuruluyor.

Ayrıca sıralama: eski pencereleri gizleyen `HideAllForms()` **gömmeden önce** çağrılmalı. Gömme
pencereleri görünür kılıyor, ters sırada kurulan sayfalar anında gizlenirdi.

**Son çare olarak** `ShellFormHost.Dispose` da `Release` çağırıyor: `Release` bir şekilde
atlanırsa pencere yine de kurtarılsın.

**Doğrulama** (izole koşum takımı, `--formhost`): gömülünce TopLevel düşüyor ve başlık gizleniyor,
bırakınca üçü de geri geliyor, pencere tekrar açılabiliyor ve `Release` unutulsa bile dispose
olmuyor — 8 kontrol, hepsi geçti.
