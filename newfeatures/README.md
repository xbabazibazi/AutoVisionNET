# newfeatures/

EVOX'a **yeni bir ekran-yakalama özelliği** eklerken açılacak ilk klasör.

Burada kod çalışmaz, derlenmez, pakete girmez. Burası, bir özelliği baştan sona
eklemenin **haritası** ve geçmiş özelliklerden çıkan **ders defteri**.

## Neden var?

Bir EVOX özelliği tek bir dosyada yaşamıyor. "VIP Key'e Item At" özelliği, çalışır
hale gelene kadar **9 ayrı dosyada 9 ayrı kayıt** gerektirdi. Bunların herhangi biri
atlandığında ortaya çıkan hata, sebebini göstermiyor:

- Dikdörtgen alanı `AreaNames` dizisine eklenmezse → ayar kaydedilir ama okunmaz.
- Kullanıcı kontrolü `InitializeServices()`'e eklenmezse → panelde hiç görünmez.
- Tetikleyici servis kapalıysa → özellik "Active" görünür, hiç çalışmaz, **log bile basmaz**.

Bu klasör, o 9 noktayı ve her birinin atlanması hâlinde ne kırılacağını yazıya döküyor.

## Dosyalar

| Dosya | Ne zaman okunur |
|---|---|
| [`01-ANATOMI.md`](01-ANATOMI.md) | Başlamadan önce — bir özellik hangi katmanlardan oluşur |
| [`02-KONTROL-LISTESI.md`](02-KONTROL-LISTESI.md) | Yazarken — sırayla işaretlenecek adımlar |
| [`03-TUZAKLAR.md`](03-TUZAKLAR.md) | Yazarken ve gözden geçirirken — bedeli ödenmiş dersler |
| [`iskelet/`](iskelet/) | Kopyala-yapıştır şablonlar |

## Kullanım

1. `01-ANATOMI.md`'yi oku, özelliğinin hangi **tetikleme tipine** girdiğine karar ver
   (Workflow mı, Sinyal mi — ikisi çok farklı iş yükü).
2. `02-KONTROL-LISTESI.md`'yi bu özellik için kopyala, adımları işaretleyerek ilerle.
3. Her adımda `03-TUZAKLAR.md`'de o adımla ilgili madde var mı diye bak.
4. Özellik bitince: **öğrendiğin yeni tuzağı `03-TUZAKLAR.md`'ye ekle.** Bu klasörün
   tek bakım kuralı bu.
