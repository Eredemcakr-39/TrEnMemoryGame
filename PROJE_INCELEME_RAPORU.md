# TrEnMemoryGame — Proje inceleme ve tamamlama listesi

İnceleme tarihi: 9 Kasım 2026. Unity: 2022.3.62f3.

**Sonuç:** Eşleştirme oyununun temel bileşenleri mevcut; ancak yayın öncesinde derleme, oyun bitişi, joker etkileşimleri, altın bakiyesi, hesap ayrımı ve başarım ödülleri düzeltilmeli. Bu rapor 56 madde içerir: 22 hata, 22 eksik uygulama, 6 olası risk, 6 ürün geliştirme önerisi. Her madde ayrı bir iş kalemi olarak ele alınabilir; bunlar 56 bağımsız çalıştırma hatası anlamına gelmez.

**Öncelik:** P0: 1 · P1: 20 · P2: 33 · P3: 2. P0 derlemeyi engelleyen iş; P1 yayın öncesi kritik düzeltme/tamamlama; P2 işlev ve ürün tamamlama; P3 deneyim iyileştirme.

## Kapsam ve doğrulama sınırı

- Projeye ait 16 çalışma zamanı C# dosyası ve 1 editör aracı okundu; üçüncü taraf DOTween/MCP kodu tam kod denetiminden geçirilmedi.
- LoginScene, MenuScene, GameScene; CardPrefab ve AchievementItem; kategori JSON dosyaları, LevelData örneği, paket ve proje ayarları incelendi.
- Üç sahne Build Settings içinde etkin ve sıralama Login → Menu → Game.
- Dört kategori JSON'u çözümlenebiliyor; her birinde 10 çift bulunuyor (40 kayıt, 35 farklı Türkçe–İngilizce çift).
- Kaydedilmiş sahne/prefab YAML'ında taranan script GUID'lerinde eksik script ve yalın yerel fileID referanslarında kayıp hedef tespit edilmedi. Bu tarama tüm asset/import/subasset doğrulamasının yerine geçmez.
- Unity MCP araçları inceleme sırasında erişilebilir değildi. Play Mode senaryosu, cihaz testi ve oyuncu derlemesi çalıştırılmadı. Bulgular kaydedilmiş dosyalar ve kaynak kod üzerinden çıkarıldı; editörde kaydedilmemiş değişiklikler kapsam dışıdır.
- Kullanıcı veritabanı ve kişisel PlayerPrefs içeriği açılmadı/değiştirilmedi. Oyun koduna, sahnelere veya ayarlara müdahale edilmedi.
- Tespit edilen tüm maddeler aşağıdadır; çalışma zamanı testleri yeni sorunlar ortaya çıkarabilir. Ürün hedefi gerektiren geliştirmeler ayrıca işaretlidir.

## Yapı ve mevcut mantık

- **Giriş:** AuthManager yerel users.json ve hesap önekli PlayerPrefs kullanıyor; LoginUIManager LoginScene'den MenuScene'e geçiyor.
- **Menü:** MainMenuUIManager ekranlar, kurulum ve sıralamayı yönetiyor. Aynı sahnede eski MenuManager gerçek joker satın alma butonlarına bağlı ve ayrı altın bakiyesi tutuyor.
- **Oyun:** GameManager kategori JSON'undan çiftleri seçip 12/16/20 kartı dört raf üzerinde dağıtıyor. Card aç/kapat/eşleşme animasyonunu yürütüyor.
- **Modlar:** Classic tüm çiftleri bulmaya dayanıyor. TimeAttack tek desteyi 60 saniyede bitirmeyi istiyor. Competitive 60 saniye içinde ardışık desteler, eşleşme başına 100 puan, hata başına −20 ve deste bitişinde 250 puan kullanıyor; dağıtım sırasında süre duruyor.
- **Jokerler:** ExtraTime, Memory, Hint, AI, HalfOpen, DoubleScore ve Risk tanımlı; oyuna üç seçim aktarılıyor.
- **İlerleme:** XP/seviye global; altın, bazı başarımlar ve jokerler hesap önekli. Bu ayrım tam uygulanmamış.

## Tüm bulgular

### 01. [P0] Oyuncu sürümünde UnityEditor bağımlılığı

- [ ] **Tür / alan:** Hata · Derleme
- **Kanıt ve etkisi:** AchievementItemUI, Editor klasörünün dışında UnityEditor.AssetDatabase.LoadAssetAtPath çağırıyor; UNITY_EDITOR koşulu yok. Editörde çalışması oyuncu derlemesini doğrulamaz.
- **Tamamlama önerisi:** İkonları Inspector/ScriptableObject ile bağla; çalışma zamanı kodundan UnityEditor çağrısını kaldır. Ardından gerçek oyuncu derlemesi al.
- **Kaynak:** [Assets/_Scripts/UI/AchievementItemUI.cs:48](<C:/Users/Erede/OneDrive/Masaüstü/TrEnMemoryGame/TrEnMemoryGame/Assets/_Scripts/UI/AchievementItemUI.cs:48>)

### 02. [P1] Eski altın bakiyesi ödülü silebilir; üst gösterge yenilenmiyor

- [ ] **Tür / alan:** Hata · Ekonomi
- **Kanıt ve etkisi:** Sahnedeki joker butonları MenuManager'a bağlı. Bu yönetici bakiyeyi Start'ta belleğe alıyor. Başarım ödülü PlayerPrefs'i değiştiriyor; sonraki alışveriş eski _currentGold'u geri yazıyor. Örnek: 100 başlangıç + 50 ödül - 50 alışveriş beklenen 100, yazılan 50. goldTexts sahnede boş; aktif üst göstergede MainMenuUIManager var.
- **Tamamlama önerisi:** Tek bir cüzdan servisi kullan; her işlem güncel bakiye üzerinde çalışsın ve değişiklik olayı tüm göstergeleri yenilesin.
- **Kaynak:** [Assets/_Scripts/MenuManager.cs:43](<C:/Users/Erede/OneDrive/Masaüstü/TrEnMemoryGame/TrEnMemoryGame/Assets/_Scripts/MenuManager.cs:43>), [Assets/_Scripts/MenuManager.cs:89](<C:/Users/Erede/OneDrive/Masaüstü/TrEnMemoryGame/TrEnMemoryGame/Assets/_Scripts/MenuManager.cs:89>), [Assets/_Scripts/UI/AchievementManager.cs:125](<C:/Users/Erede/OneDrive/Masaüstü/TrEnMemoryGame/TrEnMemoryGame/Assets/_Scripts/UI/AchievementManager.cs:125>), [Assets/Scenes/MenuScene.unity:16106](<C:/Users/Erede/OneDrive/Masaüstü/TrEnMemoryGame/TrEnMemoryGame/Assets/Scenes/MenuScene.unity:16106>)

### 03. [P1] Süre bittiğinde bekleyen eşleştirme oyunu tekrar bitirebilir

- [ ] **Tür / alan:** Hata · Oyun akışı
- **Kanıt ve etkisi:** CheckMatch 1 saniye bekliyor. GameOver oyunu pasif yapıyor ancak coroutine'i durdurmuyor; CheckMatch bekleme sonrası aktiflik kontrol etmiyor. Son çift bu aralıkta çözülürse yenilgi sonrasında galibiyet, ikinci XP/oyun sayacı veya rekabetçi tur başlangıcı oluşabilir.
- **Tamamlama önerisi:** Sonuçlandırmayı tek seferlik yap; tur kimliği ve oyun durumu doğrula; bitişte bekleyen eşleştirmeyi iptal et.
- **Kaynak:** [Assets/_Scripts/GameManager.cs:683](<C:/Users/Erede/OneDrive/Masaüstü/TrEnMemoryGame/TrEnMemoryGame/Assets/_Scripts/GameManager.cs:683>), [Assets/_Scripts/GameManager.cs:743](<C:/Users/Erede/OneDrive/Masaüstü/TrEnMemoryGame/TrEnMemoryGame/Assets/_Scripts/GameManager.cs:743>)

### 04. [P1] Jokerler eşleştirme sürerken ve oyun bittikten sonra kullanılabiliyor

- [ ] **Tür / alan:** Hata · Jokerler
- **Kanıt ve etkisi:** TryConsumeJoker sadece dağıtımı engelliyor; _isGameActive ve _isProcessing kontrolü yok. AI/HalfOpen seçilmiş kartları eşleştirebilir; bekleyen CheckMatch aynı çiftleri yeniden işleyebilir. AI yeni tur açarsa StartGame, coroutine'leri durdurup _isProcessing/_firstCard/_secondCard durumunu sıfırlamıyor.
- **Tamamlama önerisi:** Joker işlemlerini tek durum makinesinden geçir; çözümleme/bitiş sırasında engelle ve her tur başında tüm seçim durumunu sıfırla.
- **Kaynak:** [Assets/_Scripts/GameManager.cs:867](<C:/Users/Erede/OneDrive/Masaüstü/TrEnMemoryGame/TrEnMemoryGame/Assets/_Scripts/GameManager.cs:867>), [Assets/_Scripts/GameManager.cs:296](<C:/Users/Erede/OneDrive/Masaüstü/TrEnMemoryGame/TrEnMemoryGame/Assets/_Scripts/GameManager.cs:296>), [Assets/_Scripts/GameManager.cs:931](<C:/Users/Erede/OneDrive/Masaüstü/TrEnMemoryGame/TrEnMemoryGame/Assets/_Scripts/GameManager.cs:931>)

### 05. [P1] 2x skor etkisi yeni turda süresiz kalabilir

- [ ] **Tür / alan:** Hata · Jokerler
- **Kanıt ve etkisi:** StartGame StopAllCoroutines çağırıyor. DoubleScoreRoutine'in çarpanı 1'e döndüren kısmı kesiliyor; StartGame scoreMultiplier'ı sıfırlamıyor. Üst üste kullanımda eski coroutine yeni etkiyi erken bitirebilir.
- **Tamamlama önerisi:** Etkiyi bitiş zamanı üzerinden yönet; tur geçişi politikasını belirle; yeniden kullanımda süre uzatma veya engelleme uygula.
- **Kaynak:** [Assets/_Scripts/GameManager.cs:298](<C:/Users/Erede/OneDrive/Masaüstü/TrEnMemoryGame/TrEnMemoryGame/Assets/_Scripts/GameManager.cs:298>), [Assets/_Scripts/GameManager.cs:1020](<C:/Users/Erede/OneDrive/Masaüstü/TrEnMemoryGame/TrEnMemoryGame/Assets/_Scripts/GameManager.cs:1020>)

### 06. [P1] Yarı açık kart tıklaması reddedilse de kartın durumu değişiyor

- [ ] **Tür / alan:** Hata · Kartlar
- **Kanıt ve etkisi:** Card.OnCardClicked isHalfOpen=false yapıp sonra GameManager'a soruyor. Manager işlem sürüyor diye tıklamayı reddederse kart açık kalıyor, yarı açık işareti siliniyor ve normal tıklama koruması sonraki seçimi engelliyor.
- **Tamamlama önerisi:** Kart durumunu yalnızca GameManager tıklamayı kabul ettikten sonra değiştir; kabul sonucunu döndür.
- **Kaynak:** [Assets/_Scripts/Card.cs:51](<C:/Users/Erede/OneDrive/Masaüstü/TrEnMemoryGame/TrEnMemoryGame/Assets/_Scripts/Card.cs:51>), [Assets/_Scripts/GameManager.cs:665](<C:/Users/Erede/OneDrive/Masaüstü/TrEnMemoryGame/TrEnMemoryGame/Assets/_Scripts/GameManager.cs:665>)

### 07. [P1] Risk jokerinin iki eşleştirmesi tur sınırını aşabiliyor

- [ ] **Tür / alan:** Hata · Jokerler
- **Kanıt ve etkisi:** Risk iki kez ApplyAIMatch çağırıyor. İlk çağrı son çifti bitirirse GameOver veya StartGame hemen çalışıyor; ikinci çağrı oyun bittiği halde ya da yeni destenin dağıtımı sürerken devam edebiliyor.
- **Tamamlama önerisi:** İki eşleştirmeyi aynı tur içinde toplu uygula; tur bitiş kontrolünü en sonda bir kez yap.
- **Kaynak:** [Assets/_Scripts/GameManager.cs:1032](<C:/Users/Erede/OneDrive/Masaüstü/TrEnMemoryGame/TrEnMemoryGame/Assets/_Scripts/GameManager.cs:1032>), [Assets/_Scripts/GameManager.cs:950](<C:/Users/Erede/OneDrive/Masaüstü/TrEnMemoryGame/TrEnMemoryGame/Assets/_Scripts/GameManager.cs:950>)

### 08. [P2] Geçerli hedef bulunmadan envanterden joker düşülüyor

- [ ] **Tür / alan:** Hata · Jokerler
- **Kanıt ve etkisi:** AI ve HalfOpen önce tüketiyor, sonra hedef arıyor. AI yalnızca kapalı karttan başlıyor; kalan kartlar yarı açıksa hedef seçmeyebilir. HalfOpen için iki kapalı kart yokken de stok düşebilir.
- **Tamamlama önerisi:** Önce hedef ve etki koşullarını doğrula, sonra tüket. Etki oluşmazsa envanter değişmesin.
- **Kaynak:** [Assets/_Scripts/GameManager.cs:926](<C:/Users/Erede/OneDrive/Masaüstü/TrEnMemoryGame/TrEnMemoryGame/Assets/_Scripts/GameManager.cs:926>), [Assets/_Scripts/GameManager.cs:967](<C:/Users/Erede/OneDrive/Masaüstü/TrEnMemoryGame/TrEnMemoryGame/Assets/_Scripts/GameManager.cs:967>)

### 09. [P1] Farklı başarımlar birbirinin ödülünü kilitliyor

- [ ] **Tür / alan:** Hata · Başarımlar
- **Kanıt ve etkisi:** Ödül anahtarı data.id yerine prefsKey+'_Claimed'. Ach_1/Ach_2/Ach_14 aynı Ach_GamesPlayed anahtarını; Ach_11/Ach_13 aynı Ach_CardMatches anahtarını paylaşıyor. Birini almak diğerlerini de alınmış sayıyor.
- **Tamamlama önerisi:** İlerlemeyi ortak sayaçtan oku; ödül durumunu benzersiz başarım kimliğiyle sakla. Eski kayıtlar için dönüşüm kuralı ekle.
- **Kaynak:** [Assets/_Scripts/UI/AchievementManager.cs:46](<C:/Users/Erede/OneDrive/Masaüstü/TrEnMemoryGame/TrEnMemoryGame/Assets/_Scripts/UI/AchievementManager.cs:46>), [Assets/_Scripts/UI/AchievementManager.cs:114](<C:/Users/Erede/OneDrive/Masaüstü/TrEnMemoryGame/TrEnMemoryGame/Assets/_Scripts/UI/AchievementManager.cs:114>), [Assets/_Scripts/UI/AchievementItemUI.cs:70](<C:/Users/Erede/OneDrive/Masaüstü/TrEnMemoryGame/TrEnMemoryGame/Assets/_Scripts/UI/AchievementItemUI.cs:70>)

### 10. [P1] Beş başarımın ilerlemesini yazan kod yok

- [ ] **Tür / alan:** Eksik · Başarımlar
- **Kanıt ve etkisi:** Ach_CompetitiveWins, Ach_FastThinker, Ach_NoJokerWin, Ach_CategoryExplorer ve Ach_HighScores tanımlı; proje kodunda bu sayaçları artıran bir çağrı bulunmuyor. Rekabetçi mod süre sonunda GameOver(false) ile bitiyor; galibiyet tanımı da yok.
- **Tamamlama önerisi:** Galibiyet, süre, kullanılan joker, oynanan kategori kümesi ve skor olaylarını tanımlayıp ilgili sayaçları güncelle.
- **Kaynak:** [Assets/_Scripts/UI/AchievementManager.cs:50](<C:/Users/Erede/OneDrive/Masaüstü/TrEnMemoryGame/TrEnMemoryGame/Assets/_Scripts/UI/AchievementManager.cs:50>), [Assets/_Scripts/GameManager.cs:770](<C:/Users/Erede/OneDrive/Masaüstü/TrEnMemoryGame/TrEnMemoryGame/Assets/_Scripts/GameManager.cs:770>)

### 11. [P1] Gerçek mağaza alışverişleri joker satın alma başarımına sayılmıyor

- [ ] **Tür / alan:** Hata · Başarımlar
- **Kanıt ve etkisi:** Sahne jokerleri MenuManager.ButtonBuy_* metodlarına bağlı; BuyJoker içinde başarıma ilerleme yazılmıyor. Diğer, sahneye bağlı olmayan JokerStoreItem ise Ach_JokersBought yazıyor; hedef Ach_JokerBuys.
- **Tamamlama önerisi:** Satın alma tamamlandığında tek bir JokerPurchased olayı üret ve doğru başarım sayacını dinlet.
- **Kaynak:** [Assets/_Scripts/MenuManager.cs:89](<C:/Users/Erede/OneDrive/Masaüstü/TrEnMemoryGame/TrEnMemoryGame/Assets/_Scripts/MenuManager.cs:89>), [Assets/_Scripts/UI/JokerStoreItem.cs:39](<C:/Users/Erede/OneDrive/Masaüstü/TrEnMemoryGame/TrEnMemoryGame/Assets/_Scripts/UI/JokerStoreItem.cs:39>), [Assets/_Scripts/UI/AchievementManager.cs:55](<C:/Users/Erede/OneDrive/Masaüstü/TrEnMemoryGame/TrEnMemoryGame/Assets/_Scripts/UI/AchievementManager.cs:55>)

### 12. [P2] Beşli kombo başarımı açıklamasıyla aynı koşulu ölçmüyor

- [ ] **Tür / alan:** Hata · Başarımlar
- **Kanıt ve etkisi:** Her currentCombo>=5 olduğunda Ach_x5Combos bir artıyor; başarım hedefi 5. Tek beşli seri yeterli olmuyor; örneğin kesintisiz dokuz eşleştirme veya birden çok seri gerektiriyor.
- **Tamamlama önerisi:** Amaç bir kez beşli seri ise hedefi 1 yap ve yalnızca eşiğin ilk geçişinde ilerlet; alternatif olarak en yüksek seri değerini sakla.
- **Kaynak:** [Assets/_Scripts/GameManager.cs:700](<C:/Users/Erede/OneDrive/Masaüstü/TrEnMemoryGame/TrEnMemoryGame/Assets/_Scripts/GameManager.cs:700>), [Assets/_Scripts/UI/AchievementManager.cs:52](<C:/Users/Erede/OneDrive/Masaüstü/TrEnMemoryGame/TrEnMemoryGame/Assets/_Scripts/UI/AchievementManager.cs:52>)

### 13. [P2] Otomatik eşleştirmeler ve kusursuz galibiyetin kuralları tutarsız

- [ ] **Tür / alan:** Eksik · Başarımlar
- **Kanıt ve etkisi:** Manuel CheckMatch kart/kombo ilerlemesini artırıyor; AI ve HalfOpen yolları artırmıyor. Buna karşılık jokerlerle bitirilen hatasız oyun kusursuz galibiyet sayılıyor.
- **Tamamlama önerisi:** Tek ResolveMatch işlemi kullan; otomatik eşleştirmelerin hangi başarımlara sayılacağını açık bir kural haline getir.
- **Kaynak:** [Assets/_Scripts/GameManager.cs:687](<C:/Users/Erede/OneDrive/Masaüstü/TrEnMemoryGame/TrEnMemoryGame/Assets/_Scripts/GameManager.cs:687>), [Assets/_Scripts/GameManager.cs:931](<C:/Users/Erede/OneDrive/Masaüstü/TrEnMemoryGame/TrEnMemoryGame/Assets/_Scripts/GameManager.cs:931>), [Assets/_Scripts/GameManager.cs:982](<C:/Users/Erede/OneDrive/Masaüstü/TrEnMemoryGame/TrEnMemoryGame/Assets/_Scripts/GameManager.cs:982>)

### 14. [P2] Günlük oyuncu başarımında gün takibi yok

- [ ] **Tür / alan:** Eksik · Başarımlar
- **Kanıt ve etkisi:** Ach_14 sadece Ach_GamesPlayed>=1 kontrol ediyor; tarih, günlük sıfırlama veya seri takibi yok. TotalGold başarımı da toplam kazanımı değil mevcut bakiyeyi okuyor ve başlangıç bakiyesinde okuma varsayımları UI ile farklı.
- **Tamamlama önerisi:** Günlük görev için tarih/seri modeli ekle; altın başarımının mevcut bakiye mi toplam kazanım mı olduğunu belirle, başlangıç verilerini tek yerden oluştur.
- **Kaynak:** [Assets/_Scripts/UI/AchievementManager.cs:54](<C:/Users/Erede/OneDrive/Masaüstü/TrEnMemoryGame/TrEnMemoryGame/Assets/_Scripts/UI/AchievementManager.cs:54>), [Assets/_Scripts/UI/AchievementManager.cs:60](<C:/Users/Erede/OneDrive/Masaüstü/TrEnMemoryGame/TrEnMemoryGame/Assets/_Scripts/UI/AchievementManager.cs:60>), [Assets/_Scripts/UI/AchievementItemUI.cs:72](<C:/Users/Erede/OneDrive/Masaüstü/TrEnMemoryGame/TrEnMemoryGame/Assets/_Scripts/UI/AchievementItemUI.cs:72>)

### 15. [P2] Panel her açıldığında Inspector'daki başarım tanımları siliniyor

- [ ] **Tür / alan:** Hata · Başarımlar
- **Kanıt ve etkisi:** RefreshUI, InitializeDefaultAchievements'i koşulsuz çağırıp listeyi temizliyor. Sahnede tanımlanan başlık, ikon ve ileride yapılacak içerik değişiklikleri yok sayılıyor; yeniden yaratılan varsayılan ikonlar boş.
- **Tamamlama önerisi:** Tanımları ScriptableObject veya tek içerik kaynağından yükle; yalnızca liste boşsa varsayılan oluştur.
- **Kaynak:** [Assets/_Scripts/UI/AchievementManager.cs:77](<C:/Users/Erede/OneDrive/Masaüstü/TrEnMemoryGame/TrEnMemoryGame/Assets/_Scripts/UI/AchievementManager.cs:77>)

### 16. [P3] Ödül alınınca diğer başarım satırları anında yenilenmiyor

- [ ] **Tür / alan:** Hata · Başarımlar
- **Kanıt ve etkisi:** OnClaimClicked yalnızca tıklanan satırın UpdateUI metodunu çağırıyor. Ödül altını başka bir başarımı tamamlayabilir; diğer satır eski durumu gösteriyor.
- **Tamamlama önerisi:** Ödül/kayıt değişikliği olayında ilgili tüm satırları yenile.
- **Kaynak:** [Assets/_Scripts/UI/AchievementItemUI.cs:105](<C:/Users/Erede/OneDrive/Masaüstü/TrEnMemoryGame/TrEnMemoryGame/Assets/_Scripts/UI/AchievementItemUI.cs:105>), [Assets/_Scripts/UI/AchievementManager.cs:129](<C:/Users/Erede/OneDrive/Masaüstü/TrEnMemoryGame/TrEnMemoryGame/Assets/_Scripts/UI/AchievementManager.cs:129>)

### 17. [P1] XP ve seviye farklı hesaplar arasında ortak kalıyor

- [ ] **Tür / alan:** Hata · Kayıt
- **Kanıt ve etkisi:** Altın ve envanter hesap anahtarı kullanırken PlayerExp ve PlayerLevel hem oyunda hem menüde global okunup yazılıyor. Aynı cihazda hesap değişimi bu ilerlemeyi ayırmıyor.
- **Tamamlama önerisi:** XP/seviyeyi hesap kimliğine bağla; global eski verilerin hangi hesaba aktarılacağını açıkça belirle.
- **Kaynak:** [Assets/_Scripts/GameManager.cs:752](<C:/Users/Erede/OneDrive/Masaüstü/TrEnMemoryGame/TrEnMemoryGame/Assets/_Scripts/GameManager.cs:752>), [Assets/_Scripts/UI/MainMenuUIManager.cs:315](<C:/Users/Erede/OneDrive/Masaüstü/TrEnMemoryGame/TrEnMemoryGame/Assets/_Scripts/UI/MainMenuUIManager.cs:315>)

### 18. [P1] Joker seçim ekranında stok sayısı yanlış anahtardan okunuyor

- [ ] **Tür / alan:** Hata · Jokerler
- **Kanıt ve etkisi:** JokerSelectionUI PlayerPrefs.GetInt(jd.key,0) kullanıyor. Satın alma ve tüketme hesap önekli anahtarda; seçim ekranı 0/eski global sayıyı gösterebilir.
- **Tamamlama önerisi:** Tüm envanter okumalarını aynı hesap envanter servisine bağla.
- **Kaynak:** [Assets/_Scripts/UI/JokerSelectionUI.cs:127](<C:/Users/Erede/OneDrive/Masaüstü/TrEnMemoryGame/TrEnMemoryGame/Assets/_Scripts/UI/JokerSelectionUI.cs:127>), [Assets/_Scripts/GameManager.cs:185](<C:/Users/Erede/OneDrive/Masaüstü/TrEnMemoryGame/TrEnMemoryGame/Assets/_Scripts/GameManager.cs:185>)

### 19. [P2] Stoksuz ve oyun modunda işe yaramayan jokerler seçilebiliyor

- [ ] **Tür / alan:** Eksik · Jokerler
- **Kanıt ve etkisi:** Seçim listesi stok kontrol etmiyor; oyun barında stok=0 butonlar pasifleşmiyor. Classic'te ExtraTime, skor verilmeyen modlarda DoubleScore tüketilebiliyor.
- **Tamamlama önerisi:** Envanter ve mod uygunluğuna göre seçimleri sınırla; butonda neden kullanılamadığını göster.
- **Kaynak:** [Assets/_Scripts/UI/JokerSelectionUI.cs:65](<C:/Users/Erede/OneDrive/Masaüstü/TrEnMemoryGame/TrEnMemoryGame/Assets/_Scripts/UI/JokerSelectionUI.cs:65>), [Assets/_Scripts/GameManager.cs:229](<C:/Users/Erede/OneDrive/Masaüstü/TrEnMemoryGame/TrEnMemoryGame/Assets/_Scripts/GameManager.cs:229>), [Assets/_Scripts/GameManager.cs:881](<C:/Users/Erede/OneDrive/Masaüstü/TrEnMemoryGame/TrEnMemoryGame/Assets/_Scripts/GameManager.cs:881>)

### 20. [P2] Önceki joker, kart sayısı ve seviye seçimleri geri yüklenmiyor

- [ ] **Tür / alan:** Eksik · Jokerler
- **Kanıt ve etkisi:** JokerSelectionUI.OnEnable tüm seçimleri sıfırlıyor; SaveSelections verisi geri okunmuyor. MainMenuUIManager yalnızca kategoriyi geri yüklüyor; dil ve kart sayısı indeksleri sıfırdan başlıyor.
- **Tamamlama önerisi:** Hesaba veya cihaz tercihine göre seçimleri yükle ve yalnızca artık geçersiz olanları değiştir.
- **Kaynak:** [Assets/_Scripts/UI/JokerSelectionUI.cs:42](<C:/Users/Erede/OneDrive/Masaüstü/TrEnMemoryGame/TrEnMemoryGame/Assets/_Scripts/UI/JokerSelectionUI.cs:42>), [Assets/_Scripts/UI/MainMenuUIManager.cs:195](<C:/Users/Erede/OneDrive/Masaüstü/TrEnMemoryGame/TrEnMemoryGame/Assets/_Scripts/UI/MainMenuUIManager.cs:195>)

### 21. [P1] A1–C1 seçimi oynanışı değiştirmiyor

- [ ] **Tür / alan:** Eksik · İçerik
- **Kanıt ve etkisi:** Menü SelectedLanguage yazıyor; GameManager bu anahtarı hiç okumuyor. WordPair modelinde seviye alanı yok; kategori JSON'larında da CEFR etiketi bulunmuyor.
- **Tamamlama önerisi:** Seviyeyi kelime verisine ekle ve desteyi kategori+seviye ile filtrele; içerik hazır değilse seçeneği kullanılamaz olarak göster.
- **Kaynak:** [Assets/_Scripts/UI/MainMenuUIManager.cs:557](<C:/Users/Erede/OneDrive/Masaüstü/TrEnMemoryGame/TrEnMemoryGame/Assets/_Scripts/UI/MainMenuUIManager.cs:557>), [Assets/_Scripts/GameManager.cs:307](<C:/Users/Erede/OneDrive/Masaüstü/TrEnMemoryGame/TrEnMemoryGame/Assets/_Scripts/GameManager.cs:307>), [Assets/_Scripts/LevelData.cs:8](<C:/Users/Erede/OneDrive/Masaüstü/TrEnMemoryGame/TrEnMemoryGame/Assets/_Scripts/LevelData.cs:8>)

### 22. [P2] Kelime havuzu çok küçük; Karışık tüm kategorileri birleştirmiyor

- [ ] **Tür / alan:** Eksik · İçerik
- **Kanıt ve etkisi:** Dört JSON dosyasının her birinde 10 çift var: toplam 40 kayıt, 35 farklı çift. 20 kart seçilince aynı kategorinin bütün kelimeleri her oyunda tekrar geliyor. Karisik ayrı bir 10 kelimelik dosya.
- **Tamamlama önerisi:** Seviyelere göre içerik havuzunu genişlet; Karışık seçeneğini tanımlanan kategorilerin birleşimi yap veya ayrı seçki olduğunu belirt.
- **Kaynak:** [Assets/Resources/Categories/Hayvanlar.json:1](<C:/Users/Erede/OneDrive/Masaüstü/TrEnMemoryGame/TrEnMemoryGame/Assets/Resources/Categories/Hayvanlar.json:1>), [Assets/Resources/Categories/Karisik.json:1](<C:/Users/Erede/OneDrive/Masaüstü/TrEnMemoryGame/TrEnMemoryGame/Assets/Resources/Categories/Karisik.json:1>), [Assets/Resources/Categories/Bitkiler.json:1](<C:/Users/Erede/OneDrive/Masaüstü/TrEnMemoryGame/TrEnMemoryGame/Assets/Resources/Categories/Bitkiler.json:1>), [Assets/Resources/Categories/Yiyecekler.json:1](<C:/Users/Erede/OneDrive/Masaüstü/TrEnMemoryGame/TrEnMemoryGame/Assets/Resources/Categories/Yiyecekler.json:1>)

### 23. [P2] Boş/bozuk kategori ve geçersiz kart sayısı için kurtarma akışı yok

- [ ] **Tür / alan:** Risk · Oyun akışı
- **Kanıt ve etkisi:** JSON çözümleme try/catch ile korunmuyor; boş wordPairs sıfır kartlı aktif oyun açabilir. Kart sayısı 12/16/20 ile sınırlandırılmıyor; tüm panel referansları da doğrulanmıyor. Şu anki dört JSON geçerli.
- **Tamamlama önerisi:** Oyuna başlamadan içerik/çift sayısı, kart sayısı ve zorunlu referansları doğrula; hatada açıklama gösterip menüye dön.
- **Kaynak:** [Assets/_Scripts/GameManager.cs:312](<C:/Users/Erede/OneDrive/Masaüstü/TrEnMemoryGame/TrEnMemoryGame/Assets/_Scripts/GameManager.cs:312>), [Assets/_Scripts/GameManager.cs:333](<C:/Users/Erede/OneDrive/Masaüstü/TrEnMemoryGame/TrEnMemoryGame/Assets/_Scripts/GameManager.cs:333>), [Assets/_Scripts/GameManager.cs:389](<C:/Users/Erede/OneDrive/Masaüstü/TrEnMemoryGame/TrEnMemoryGame/Assets/_Scripts/GameManager.cs:389>)

### 24. [P2] Eşleştirme kimliği olarak GetHashCode kullanılıyor

- [ ] **Tür / alan:** Risk · Kartlar
- **Kanıt ve etkisi:** Her WordPair için eş kimliği pair.GetHashCode(). Bu değer benzersiz kimlik garantisi vermez ve kayıt/öğrenme takibi için kalıcı değildir. Mevcut içerikte çakışma gözlenmiş değil.
- **Tamamlama önerisi:** Deste içinde çift indeksi veya içerikte sabit wordId kullan; Türkçe/İngilizce tarafını ayrıca sakla.
- **Kaynak:** [Assets/_Scripts/GameManager.cs:363](<C:/Users/Erede/OneDrive/Masaüstü/TrEnMemoryGame/TrEnMemoryGame/Assets/_Scripts/GameManager.cs:363>), [Assets/_Scripts/LevelData.cs:8](<C:/Users/Erede/OneDrive/Masaüstü/TrEnMemoryGame/TrEnMemoryGame/Assets/_Scripts/LevelData.cs:8>)

### 25. [P2] Farklı zorluk ve joker koşulları aynı skor sıralamasına giriyor

- [ ] **Tür / alan:** Eksik · Rekabet
- **Kanıt ve etkisi:** 12/16/20 kart ve farklı kategoriler aynı CompetitiveScore'a yazılıyor. Her eşleşme 100, her biten tur 250 puan; 12 kartta tur bonusu çift başına daha yüksek. Satın alınan jokerler de aynı sıralamaya etki ediyor.
- **Tamamlama önerisi:** Dereceli mod için sabit kurallar veya kart sayısı/kategori/seviye bazlı tablolar tanımla; jokerli ve jokersiz koşulları ayır.
- **Kaynak:** [Assets/_Scripts/GameManager.cs:694](<C:/Users/Erede/OneDrive/Masaüstü/TrEnMemoryGame/TrEnMemoryGame/Assets/_Scripts/GameManager.cs:694>), [Assets/_Scripts/GameManager.cs:709](<C:/Users/Erede/OneDrive/Masaüstü/TrEnMemoryGame/TrEnMemoryGame/Assets/_Scripts/GameManager.cs:709>), [Assets/_Scripts/GameManager.cs:816](<C:/Users/Erede/OneDrive/Masaüstü/TrEnMemoryGame/TrEnMemoryGame/Assets/_Scripts/GameManager.cs:816>)

### 26. [P2] Aynı sonuç eski ilk beş listesine birden fazla kez eklenebiliyor

- [ ] **Tür / alan:** Hata · Rekabet
- **Kanıt ve etkisi:** SaveHighScore GameOver'da ve ardından RestartGame/ReturnToMainMenu'da yeniden çağrılıyor. Hesaba ait en iyi skor korunuyor, ancak global HighScore1..5 listesinde aynı koşu ikinci kez alt sıraya yazılabiliyor; global liste hesaplar arasında da ortak.
- **Tamamlama önerisi:** Koşu sonucunu kimliğiyle bir kez kaydet; yalnızca tek kişisel rekor gerekiyorsa eski global listeyi kaldır.
- **Kaynak:** [Assets/_Scripts/GameManager.cs:777](<C:/Users/Erede/OneDrive/Masaüstü/TrEnMemoryGame/TrEnMemoryGame/Assets/_Scripts/GameManager.cs:777>), [Assets/_Scripts/GameManager.cs:804](<C:/Users/Erede/OneDrive/Masaüstü/TrEnMemoryGame/TrEnMemoryGame/Assets/_Scripts/GameManager.cs:804>), [Assets/_Scripts/GameManager.cs:830](<C:/Users/Erede/OneDrive/Masaüstü/TrEnMemoryGame/TrEnMemoryGame/Assets/_Scripts/GameManager.cs:830>)

### 27. [P2] Liderlik tablosu çevrimiçi değil; sabit bot skorları içeriyor

- [ ] **Tür / alan:** Eksik · Rekabet
- **Kanıt ve etkisi:** UpdateLeaderboard bu cihazın users.json ve PlayerPrefs kayıtlarını okuyor, kalan satırları 4800..800 sabit bot puanlarıyla dolduruyor. Kod bu botları UI'da ayırt etmiyor.
- **Tamamlama önerisi:** Çevrimdışı tabloyu açıkça adlandır ve botları etiketle; gerçek küresel rekabet hedefleniyorsa sunucuda doğrulanan sıralama kur.
- **Kaynak:** [Assets/_Scripts/UI/MainMenuUIManager.cs:348](<C:/Users/Erede/OneDrive/Masaüstü/TrEnMemoryGame/TrEnMemoryGame/Assets/_Scripts/UI/MainMenuUIManager.cs:348>), [Assets/_Scripts/UI/MainMenuUIManager.cs:379](<C:/Users/Erede/OneDrive/Masaüstü/TrEnMemoryGame/TrEnMemoryGame/Assets/_Scripts/UI/MainMenuUIManager.cs:379>)

### 28. [P2] Kullanıcı listesi JSON modeli yerine metin aramasıyla ayrıştırılıyor

- [ ] **Tür / alan:** Risk · Rekabet
- **Kanıt ve etkisi:** Leaderboard e-posta alanlarını IndexOf ve Substring ile arıyor, 100 iterasyonda duruyor. Biçim/kaçış değişiklikleri ve daha fazla hesap eksik veya yanlış liste üretebilir.
- **Tamamlama önerisi:** Auth veri sağlayıcısından tipli profil listesi al; sıralama UI'ı kullanıcı dosyasını doğrudan okumasın.
- **Kaynak:** [Assets/_Scripts/UI/MainMenuUIManager.cs:351](<C:/Users/Erede/OneDrive/Masaüstü/TrEnMemoryGame/TrEnMemoryGame/Assets/_Scripts/UI/MainMenuUIManager.cs:351>)

### 29. [P1] Şifre hash'i gerçekte geri çevrilebilir Base64

- [ ] **Tür / alan:** Hata · Giriş
- **Kanıt ve etkisi:** passwordHash alanına Encode(password) yazılıyor; Encode sadece UTF-8 Base64 dönüşümü. Bu, şifre hashleme veya şifreleme sağlamıyor.
- **Tamamlama önerisi:** Gerçek hesap hedefleniyorsa doğrulamayı güvenilir sunucuya taşı; yerel prototipte gerçek şifre isteme. Yerel doğrulama korunacaksa tuzlu, yavaş parola hash'i ve veri geçişi kullan.
- **Kaynak:** [Assets/_Scripts/Auth/AuthManager.cs:83](<C:/Users/Erede/OneDrive/Masaüstü/TrEnMemoryGame/TrEnMemoryGame/Assets/_Scripts/Auth/AuthManager.cs:83>), [Assets/_Scripts/Auth/AuthManager.cs:211](<C:/Users/Erede/OneDrive/Masaüstü/TrEnMemoryGame/TrEnMemoryGame/Assets/_Scripts/Auth/AuthManager.cs:211>)

### 30. [P1] Oturum geri yükleme yalnızca kaydedilmiş e-posta metnine güveniyor

- [ ] **Tür / alan:** Hata · Giriş
- **Kanıt ve etkisi:** TryRestoreSession PlayerPrefs'te herhangi bir boş olmayan LoggedInEmail varsa başarılı dönüyor; kullanıcı dosyasında hesap var mı kontrol etmiyor, kimlik doğrulayan oturum yok. LoginUIManager bunu menüye geçmek için yeterli kabul ediyor.
- **Tamamlama önerisi:** Yerel profil seçimi ile gerçek giriş ayrımını yap; yerelde hesap varlığını kontrol et, çevrimiçi girişte geçerli oturum/token doğrula.
- **Kaynak:** [Assets/_Scripts/Auth/AuthManager.cs:156](<C:/Users/Erede/OneDrive/Masaüstü/TrEnMemoryGame/TrEnMemoryGame/Assets/_Scripts/Auth/AuthManager.cs:156>), [Assets/_Scripts/Auth/LoginUIManager.cs:78](<C:/Users/Erede/OneDrive/Masaüstü/TrEnMemoryGame/TrEnMemoryGame/Assets/_Scripts/Auth/LoginUIManager.cs:78>)

### 31. [P1] Dosya hatasında kayıt başarılı denebilir ve eski hesaplar silinebilir

- [ ] **Tür / alan:** Hata · Kayıt
- **Kanıt ve etkisi:** SaveDatabase hatayı loglayıp yutuyor; Register yine başarı dönüyor. LoadDatabase bozuk/okunamayan dosyada boş veritabanı veriyor; sonraki kayıt bunu eski dosyanın üstüne yazabilir. users:null gibi yapılar da doğrulanmıyor.
- **Tamamlama önerisi:** Okuma/yazma sonucunu çağırana döndür; bozuk veriyi yedekle; geçici dosya ve atomik değiştirme kullan; hata durumunda boş veriyle üzerine yazma.
- **Kaynak:** [Assets/_Scripts/Auth/AuthManager.cs:95](<C:/Users/Erede/OneDrive/Masaüstü/TrEnMemoryGame/TrEnMemoryGame/Assets/_Scripts/Auth/AuthManager.cs:95>), [Assets/_Scripts/Auth/AuthManager.cs:178](<C:/Users/Erede/OneDrive/Masaüstü/TrEnMemoryGame/TrEnMemoryGame/Assets/_Scripts/Auth/AuthManager.cs:178>), [Assets/_Scripts/Auth/AuthManager.cs:192](<C:/Users/Erede/OneDrive/Masaüstü/TrEnMemoryGame/TrEnMemoryGame/Assets/_Scripts/Auth/AuthManager.cs:192>)

### 32. [P2] Google giriş butonları yalnızca bilgi yazıyor

- [ ] **Tür / alan:** Eksik · Giriş
- **Kanıt ve etkisi:** OnGoogleClicked gerçek sağlayıcıya bağlanmıyor; 'yakında' mesajı gösteriyor. Butonlar hem giriş hem kayıt sahnesinde bağlı.
- **Tamamlama önerisi:** Entegrasyonu tamamla veya desteklenmeyen özelliği kullanıcıya açıkça pasif göster.
- **Kaynak:** [Assets/_Scripts/Auth/LoginUIManager.cs:164](<C:/Users/Erede/OneDrive/Masaüstü/TrEnMemoryGame/TrEnMemoryGame/Assets/_Scripts/Auth/LoginUIManager.cs:164>)

### 33. [P2] Şifremi unuttum akışı gönderim yapmıyor

- [ ] **Tür / alan:** Eksik · Giriş
- **Kanıt ve etkisi:** OnForgotPasswordClicked sadece e-posta girilmesini söylüyor; gönderim, doğrulama veya yeni şifre işlemi yok.
- **Tamamlama önerisi:** Seçilen hesap altyapısının şifre sıfırlama akışını ekle; gönderim/hata/sonuç ekranlarını tamamla.
- **Kaynak:** [Assets/_Scripts/Auth/LoginUIManager.cs:174](<C:/Users/Erede/OneDrive/Masaüstü/TrEnMemoryGame/TrEnMemoryGame/Assets/_Scripts/Auth/LoginUIManager.cs:174>)

### 34. [P2] Cihazlar arası kayıt ve misafiri hesaba aktarma yok

- [ ] **Tür / alan:** İyileştirme · Kayıt
- **Kanıt ve etkisi:** Hesaplar users.json'da, ilerleme PlayerPrefs'te yerel. Misafir tek sabit kimlik kullanıyor; Login/Register sırasında misafir ilerlemesini yeni hesaba birleştiren kod yok.
- **Tamamlama önerisi:** Ürün hedefi gerektiriyorsa bulut profil, yedekleme ve misafir hesabını bağlama akışı ekle; çevrimdışı ürünse yerel profil sınırını açıkla.
- **Kaynak:** [Assets/_Scripts/Auth/AuthManager.cs:52](<C:/Users/Erede/OneDrive/Masaüstü/TrEnMemoryGame/TrEnMemoryGame/Assets/_Scripts/Auth/AuthManager.cs:52>), [Assets/_Scripts/Auth/AuthManager.cs:138](<C:/Users/Erede/OneDrive/Masaüstü/TrEnMemoryGame/TrEnMemoryGame/Assets/_Scripts/Auth/AuthManager.cs:138>), [Assets/_Scripts/Auth/AuthManager.cs:225](<C:/Users/Erede/OneDrive/Masaüstü/TrEnMemoryGame/TrEnMemoryGame/Assets/_Scripts/Auth/AuthManager.cs:225>)

### 35. [P1] Dokuz sandık, bir güçlendirici ve bir altın butonu işlemsiz

- [ ] **Tür / alan:** Eksik · Mağaza
- **Kanıt ve etkisi:** MenuScene'de 9 ChestItem_*/BuyBtn, BuyBoosterBtn ve BuyGoldBtn için onClick kaydı boş. Bunları bağlayan sahne bileşeni veya Start dinleyicisi yok; ChestStoreItem sahneye eklenmiş değil.
- **Tamamlama önerisi:** Her ürünü tanımına ve satın alma işlemine bağla; fiyat, ödül ve stok göstergelerini sonuçla eşleştir.
- **Kaynak:** [Assets/Scenes/MenuScene.unity:474](<C:/Users/Erede/OneDrive/Masaüstü/TrEnMemoryGame/TrEnMemoryGame/Assets/Scenes/MenuScene.unity:474>), [Assets/Scenes/MenuScene.unity:16559](<C:/Users/Erede/OneDrive/Masaüstü/TrEnMemoryGame/TrEnMemoryGame/Assets/Scenes/MenuScene.unity:16559>), [Assets/Scenes/MenuScene.unity:30631](<C:/Users/Erede/OneDrive/Masaüstü/TrEnMemoryGame/TrEnMemoryGame/Assets/Scenes/MenuScene.unity:30631>), [Assets/_Scripts/UI/MainMenuUIManager.cs:206](<C:/Users/Erede/OneDrive/Masaüstü/TrEnMemoryGame/TrEnMemoryGame/Assets/_Scripts/UI/MainMenuUIManager.cs:206>)

### 36. [P1] Sandık ve güçlendirici satın alma metotları ödül/etki vermiyor

- [ ] **Tür / alan:** Eksik · Mağaza
- **Kanıt ve etkisi:** BuyBoosterItem, BuyChestItem ve ChestStoreItem.BuyChest yalnızca altın eksiltiyor/log yazıyor. Sandık içerik tablosu, ödül dağıtımı, envanter kaydı veya güçlendirici süresi/etkisi yok. Bu metotlar bağlansa bile ürün teslimi tamamlanmış olmayacak.
- **Tamamlama önerisi:** Ödeme ve teslimi tek işlemde uygula; sandık ödül havuzu ve güçlendirici etki tanımlarını ekle.
- **Kaynak:** [Assets/_Scripts/UI/MainMenuUIManager.cs:669](<C:/Users/Erede/OneDrive/Masaüstü/TrEnMemoryGame/TrEnMemoryGame/Assets/_Scripts/UI/MainMenuUIManager.cs:669>), [Assets/_Scripts/UI/MainMenuUIManager.cs:686](<C:/Users/Erede/OneDrive/Masaüstü/TrEnMemoryGame/TrEnMemoryGame/Assets/_Scripts/UI/MainMenuUIManager.cs:686>), [Assets/_Scripts/ChestStoreItem.cs:10](<C:/Users/Erede/OneDrive/Masaüstü/TrEnMemoryGame/TrEnMemoryGame/Assets/_Scripts/ChestStoreItem.cs:10>)

### 37. [P1] Koruma adlı ürün yapay zekâ jokeri satın aldırıyor

- [ ] **Tür / alan:** Hata · Mağaza
- **Kanıt ve etkisi:** MenuScene'deki JokerItem_jokerkoruma/jokerkoruma butonunun persistent onClick metodu ButtonBuy_AI. Gerçek Koruma joker tanımı/oyun etkisi yok.
- **Tamamlama önerisi:** Koruma'nın kuralını belirleyip kendi ürün kimliği ve etkisini ekle veya ürünü kaldır.
- **Kaynak:** [Assets/Scenes/MenuScene.unity:38305](<C:/Users/Erede/OneDrive/Masaüstü/TrEnMemoryGame/TrEnMemoryGame/Assets/Scenes/MenuScene.unity:38305>), [Assets/_Scripts/MenuManager.cs:125](<C:/Users/Erede/OneDrive/Masaüstü/TrEnMemoryGame/TrEnMemoryGame/Assets/_Scripts/MenuManager.cs:125>)

### 38. [P2] Alternatif satın alma kodlarında anahtarlar uyuşmuyor

- [ ] **Tür / alan:** Risk · Ekonomi
- **Kanıt ve etkisi:** MainMenuUIManager'ın alternatif yolu Joker_EkstraZaman/Joker_2xSkor/Joker_Radar/Joker_RastgeleAc yazar; GameManager ExtraTime/DoubleScore/Hint/HalfOpen okur. Bu yol mevcut sahnede jokerbuttons bulunmadığı için devreye girmiyor. Sahneye bağlı olmayan JokerStoreItem da global sayıyı okuyup hesaplı anahtara yazıyor.
- **Tamamlama önerisi:** Kullanılmayan yolları kaldır veya tek ürün kataloğu ve envanter API'ına yönlendir; eski anahtarlar için dönüşüm ekle.
- **Kaynak:** [Assets/_Scripts/UI/MainMenuUIManager.cs:242](<C:/Users/Erede/OneDrive/Masaüstü/TrEnMemoryGame/TrEnMemoryGame/Assets/_Scripts/UI/MainMenuUIManager.cs:242>), [Assets/_Scripts/UI/MainMenuUIManager.cs:272](<C:/Users/Erede/OneDrive/Masaüstü/TrEnMemoryGame/TrEnMemoryGame/Assets/_Scripts/UI/MainMenuUIManager.cs:272>), [Assets/_Scripts/UI/JokerStoreItem.cs:34](<C:/Users/Erede/OneDrive/Masaüstü/TrEnMemoryGame/TrEnMemoryGame/Assets/_Scripts/UI/JokerStoreItem.cs:34>)

### 39. [P2] Oyun tekrarından yenilenebilir altın kazanma döngüsü yok

- [ ] **Tür / alan:** İyileştirme · Ekonomi
- **Kanıt ve etkisi:** GameOver XP ve başarımlar veriyor; doğrudan oyun altını yok. Başlangıç altını ve tek seferlik başarım ödülleri harcandıktan sonra normal oyunla altın toplama yolu bulunmuyor; altın paketi butonu da bağlı değil.
- **Tamamlama önerisi:** Performansa bağlı ölçülü oyun ödülü/günlük görev ekle; ödül, joker fiyatı ve tüketim hızını birlikte dengele.
- **Kaynak:** [Assets/_Scripts/GameManager.cs:743](<C:/Users/Erede/OneDrive/Masaüstü/TrEnMemoryGame/TrEnMemoryGame/Assets/_Scripts/GameManager.cs:743>), [Assets/_Scripts/UI/AchievementManager.cs:125](<C:/Users/Erede/OneDrive/Masaüstü/TrEnMemoryGame/TrEnMemoryGame/Assets/_Scripts/UI/AchievementManager.cs:125>)

### 40. [P2] Alışveriş ve joker başarısızlığı çoğunlukla yalnızca konsola yazılıyor

- [ ] **Tür / alan:** Eksik · Arayüz
- **Kanıt ve etkisi:** Yetersiz altın MenuManager/MainMenuUIManager'da Debug.Log; TryConsumeJoker stok yoksa sessizce false döndürüyor. Kullanıcı işlemin neden olmadığını ekranda göremiyor.
- **Tamamlama önerisi:** Başarı/hata bildirimi, yeterli bakiye/uygun stok için buton durumu ve ürün açıklaması ekle.
- **Kaynak:** [Assets/_Scripts/MenuManager.cs:104](<C:/Users/Erede/OneDrive/Masaüstü/TrEnMemoryGame/TrEnMemoryGame/Assets/_Scripts/MenuManager.cs:104>), [Assets/_Scripts/UI/MainMenuUIManager.cs:288](<C:/Users/Erede/OneDrive/Masaüstü/TrEnMemoryGame/TrEnMemoryGame/Assets/_Scripts/UI/MainMenuUIManager.cs:288>), [Assets/_Scripts/GameManager.cs:867](<C:/Users/Erede/OneDrive/Masaüstü/TrEnMemoryGame/TrEnMemoryGame/Assets/_Scripts/GameManager.cs:867>)

### 41. [P1] G ve J geliştirme hileleri oyuncu sürümüne açık

- [ ] **Tür / alan:** Eksik · Yayın
- **Kanıt ve etkisi:** MenuManager ve MainMenuUIManager G tuşuyla altın değiştiriyor; GameManager J tuşuyla tüm joker sayılarını 5'e ayarlıyor. UNITY_EDITOR/DEVELOPMENT_BUILD koşulu yok. İki aktif menü yöneticisi aynı G tuşunu da işliyor.
- **Tamamlama önerisi:** Hileleri yalnızca geliştirme derlemesine al; yayın sürümünde kaldır. J'nin ekleme değil 5'e ayarlama yaptığını da düzelt.
- **Kaynak:** [Assets/_Scripts/MenuManager.cs:28](<C:/Users/Erede/OneDrive/Masaüstü/TrEnMemoryGame/TrEnMemoryGame/Assets/_Scripts/MenuManager.cs:28>), [Assets/_Scripts/UI/MainMenuUIManager.cs:294](<C:/Users/Erede/OneDrive/Masaüstü/TrEnMemoryGame/TrEnMemoryGame/Assets/_Scripts/UI/MainMenuUIManager.cs:294>), [Assets/_Scripts/GameManager.cs:267](<C:/Users/Erede/OneDrive/Masaüstü/TrEnMemoryGame/TrEnMemoryGame/Assets/_Scripts/GameManager.cs:267>)

### 42. [P2] Seviye ve XP göstergeleri sahnede bağlı değil

- [ ] **Tür / alan:** Eksik · Arayüz
- **Kanıt ve etkisi:** MainMenuUIManager.levelText ve expText referansları MenuScene'de fileID:0. İlerleme hesaplanıyor ama bu alanlar üst kullanıcı çubuğunda gösterilmiyor.
- **Tamamlama önerisi:** Profil/seviye/XP görsellerini oluşturup bağla; ödül ve seviye atlama sonucunu oyun bitişinde de göster.
- **Kaynak:** [Assets/Scenes/MenuScene.unity:25727](<C:/Users/Erede/OneDrive/Masaüstü/TrEnMemoryGame/TrEnMemoryGame/Assets/Scenes/MenuScene.unity:25727>), [Assets/_Scripts/UI/MainMenuUIManager.cs:315](<C:/Users/Erede/OneDrive/Masaüstü/TrEnMemoryGame/TrEnMemoryGame/Assets/_Scripts/UI/MainMenuUIManager.cs:315>)

### 43. [P2] Türkçe metinlerin bir kısmı kaynakta bozulmuş

- [ ] **Tür / alan:** Hata · Arayüz
- **Kanıt ve etkisi:** UTF-8 olarak okunduğunda varsayılan başarımlarda 'Ä°lk AdÄ±m', ödül butonunda 'Ã–DÃœLÃœ AL' gibi bozuk karakter dizileri var. RefreshUI doğru sahne metinlerini bu kod değerleriyle değiştirebiliyor. Bazı ikon dosyası yolları da eski/bozuk adlara işaret ediyor.
- **Tamamlama önerisi:** Kaynakları tek UTF-8 düzenine getir; oyuncu metinlerini merkezi içerik/lokalizasyon dosyasına taşı; gerçek dosya adı ve font karakterlerini doğrula.
- **Kaynak:** [Assets/_Scripts/UI/AchievementManager.cs:47](<C:/Users/Erede/OneDrive/Masaüstü/TrEnMemoryGame/TrEnMemoryGame/Assets/_Scripts/UI/AchievementManager.cs:47>), [Assets/_Scripts/UI/AchievementItemUI.cs:40](<C:/Users/Erede/OneDrive/Masaüstü/TrEnMemoryGame/TrEnMemoryGame/Assets/_Scripts/UI/AchievementItemUI.cs:40>), [Assets/_Scripts/UI/AchievementItemUI.cs:95](<C:/Users/Erede/OneDrive/Masaüstü/TrEnMemoryGame/TrEnMemoryGame/Assets/_Scripts/UI/AchievementItemUI.cs:95>)

### 44. [P2] Dikey tasarımda dönüş ve güvenli ekran alanı yönetimi yok

- [ ] **Tür / alan:** Risk · Ekran uyumu
- **Kanıt ve etkisi:** Üç sahnenin CanvasScaler'ı 1080x1920. PlayerSettings otomatik yön değişimine ve dört yöne izin veriyor. Kodda Screen.safeArea ya da ekran değişince kart ızgarasını yeniden ölçen akış yok. Farklı cihazda taşma/çentik sorunu canlı test edilmedi.
- **Tamamlama önerisi:** Mobil hedefleniyorsa yön politikasını sabitle veya yatay düzen ekle; safe area ve boyut değişiminde yeniden yerleşim uygula.
- **Kaynak:** [ProjectSettings/ProjectSettings.asset:11](<C:/Users/Erede/OneDrive/Masaüstü/TrEnMemoryGame/TrEnMemoryGame/ProjectSettings/ProjectSettings.asset:11>), [ProjectSettings/ProjectSettings.asset:61](<C:/Users/Erede/OneDrive/Masaüstü/TrEnMemoryGame/TrEnMemoryGame/ProjectSettings/ProjectSettings.asset:61>), [Assets/_Scripts/GameManager.cs:452](<C:/Users/Erede/OneDrive/Masaüstü/TrEnMemoryGame/TrEnMemoryGame/Assets/_Scripts/GameManager.cs:452>), [Assets/Scenes/GameScene.unity:407](<C:/Users/Erede/OneDrive/Masaüstü/TrEnMemoryGame/TrEnMemoryGame/Assets/Scenes/GameScene.unity:407>)

### 45. [P2] Duraklatma, geri tuşu ve uygulamadan ayrılma akışı yok

- [ ] **Tür / alan:** Eksik · Oyun akışı
- **Kanıt ve etkisi:** Oyun kodunda pause/resume veya OnApplicationPause/OnApplicationFocus işlemi bulunmuyor. GameScene'deki çıkış butonu doğrudan menü yükler; devam etme/kaydetme/çıkış uyarısı yok. Yeniden başlatma koşuyu baştan başlatıyor.
- **Tamamlama önerisi:** Duraklat/devam et/çık menüsü ekle; geri tuşu ve arka plandan dönüş için süre ve aktif joker politikasını belirle.
- **Kaynak:** [Assets/_Scripts/GameManager.cs:267](<C:/Users/Erede/OneDrive/Masaüstü/TrEnMemoryGame/TrEnMemoryGame/Assets/_Scripts/GameManager.cs:267>), [Assets/_Scripts/GameManager.cs:804](<C:/Users/Erede/OneDrive/Masaüstü/TrEnMemoryGame/TrEnMemoryGame/Assets/_Scripts/GameManager.cs:804>), [Assets/Scenes/GameScene.unity:2325](<C:/Users/Erede/OneDrive/Masaüstü/TrEnMemoryGame/TrEnMemoryGame/Assets/Scenes/GameScene.unity:2325>)

### 46. [P2] Sonuç ekranı performansı ve kazanımları açıklamıyor

- [ ] **Tür / alan:** İyileştirme · Oyun deneyimi
- **Kanıt ve etkisi:** GameOver sonucu kazan/kaybet veya skor metniyle veriyor. Süre, deneme, hata, doğruluk, bulunan çift, kazanılan XP/altın ve yeni rekor ayrıntıları gösterilmiyor.
- **Tamamlama önerisi:** Koşu özeti oluştur; performansı, ödülü, rekoru ve tekrar oyna/menü kararını aynı ekranda göster.
- **Kaynak:** [Assets/_Scripts/GameManager.cs:743](<C:/Users/Erede/OneDrive/Masaüstü/TrEnMemoryGame/TrEnMemoryGame/Assets/_Scripts/GameManager.cs:743>), [Assets/_Scripts/GameManager.cs:786](<C:/Users/Erede/OneDrive/Masaüstü/TrEnMemoryGame/TrEnMemoryGame/Assets/_Scripts/GameManager.cs:786>)

### 47. [P2] Kelime öğrenme takibi ve oyun sonrası tekrar döngüsü yok

- [ ] **Tür / alan:** İyileştirme · Öğrenme
- **Kanıt ve etkisi:** WordPair yalnızca iki metin alanından oluşuyor. Hangi kelimenin öğrenildiği/karıştırıldığı kaydedilmiyor; telaffuz, örnek, oyun sonu kelime özeti veya aralıklı tekrar akışı yok.
- **Tamamlama önerisi:** Önce wordId bazlı başarı/hata ve oyun sonu kelime tekrarını ekle; sonra isteğe bağlı telaffuz, örnek cümle ve tekrar planı geliştir.
- **Kaynak:** [Assets/_Scripts/LevelData.cs:8](<C:/Users/Erede/OneDrive/Masaüstü/TrEnMemoryGame/TrEnMemoryGame/Assets/_Scripts/LevelData.cs:8>), [Assets/_Scripts/GameManager.cs:687](<C:/Users/Erede/OneDrive/Masaüstü/TrEnMemoryGame/TrEnMemoryGame/Assets/_Scripts/GameManager.cs:687>)

### 48. [P3] Dağıtım ve yapay yükleme beklemeleri uzun

- [ ] **Tür / alan:** İyileştirme · Oyun deneyimi
- **Kanıt ve etkisi:** Menü yükleme çubuğu gerçek yükleme işine bağlı olmadan 2 saniye oynuyor. İlk kart dağıtımı varsayılan sahne ayarlarıyla yaklaşık 7,6/8,8/10 saniye (12/16/20 kart) bekletiyor. Rekabetçi yeni turda da kart başı 0,3 saniye dağıtım devam ediyor; bu sırada sayaç duruyor.
- **Tamamlama önerisi:** Yükleme göstergesini gerçek asenkron işe bağla; hızlı/geçilebilir dağıtım ve kısa rekabetçi tur geçişi tasarla.
- **Kaynak:** [Assets/_Scripts/UI/MainMenuUIManager.cs:115](<C:/Users/Erede/OneDrive/Masaüstü/TrEnMemoryGame/TrEnMemoryGame/Assets/_Scripts/UI/MainMenuUIManager.cs:115>), [Assets/_Scripts/GameManager.cs:617](<C:/Users/Erede/OneDrive/Masaüstü/TrEnMemoryGame/TrEnMemoryGame/Assets/_Scripts/GameManager.cs:617>), [Assets/_Scripts/GameManager.cs:620](<C:/Users/Erede/OneDrive/Masaüstü/TrEnMemoryGame/TrEnMemoryGame/Assets/_Scripts/GameManager.cs:620>)

### 49. [P2] Animasyonların yaşam döngüsü ve tıklama engellemesi tamamlanmamış

- [ ] **Tür / alan:** Risk · Animasyon
- **Kanıt ve etkisi:** Card ve menü tween'leri saklanıp sahne kapanışında açıkça iptal edilmiyor; hızlı popup aç/kapa işlemleri aynı ölçeğe birden fazla tween başlatabilir. GhostCard Image/Text varsayılan raycastTarget değerini kapatmıyor. Bu etkilerin canlı oyundaki sonucu doğrulanmadı.
- **Tamamlama önerisi:** Tween'leri hedef yaşam döngüsüne bağla, aynı hedeftekini yenilemeden önce durdur; dekoratif ghost/overlay raycast davranışını açıkça ayarla.
- **Kaynak:** [Assets/_Scripts/Card.cs:103](<C:/Users/Erede/OneDrive/Masaüstü/TrEnMemoryGame/TrEnMemoryGame/Assets/_Scripts/Card.cs:103>), [Assets/_Scripts/Card.cs:150](<C:/Users/Erede/OneDrive/Masaüstü/TrEnMemoryGame/TrEnMemoryGame/Assets/_Scripts/Card.cs:150>), [Assets/_Scripts/UI/MainMenuUIManager.cs:427](<C:/Users/Erede/OneDrive/Masaüstü/TrEnMemoryGame/TrEnMemoryGame/Assets/_Scripts/UI/MainMenuUIManager.cs:427>)

### 50. [P2] Panel kurulum aracı mevcut kart temizleme mantığıyla uyuşmuyor

- [ ] **Tür / alan:** Hata · Editör araçları
- **Kanıt ve etkisi:** SetupPanelsHelper panellere doğrudan GridLayoutGroup ekliyor, CardGridArea/BackgroundImage oluşturmuyor. GameManager kartları doğrudan panele koymayı destekliyor ama eski kartları yalnızca CardGridArea içinden siliyor. Araçla yeniden kurulmuş sahnede rekabetçi turlarda eski kartlar kalabilir. Mevcut sahnede dört CardGridArea var.
- **Tamamlama önerisi:** Kurulum aracını mevcut hiyerarşiyle eşleştir; alternatif parent durumunda da yalnızca eski kartları temizle; Undo ve sahne kaydı desteği ekle.
- **Kaynak:** [Assets/Editor/SetupPanelsHelper.cs:58](<C:/Users/Erede/OneDrive/Masaüstü/TrEnMemoryGame/TrEnMemoryGame/Assets/Editor/SetupPanelsHelper.cs:58>), [Assets/_Scripts/GameManager.cs:413](<C:/Users/Erede/OneDrive/Masaüstü/TrEnMemoryGame/TrEnMemoryGame/Assets/_Scripts/GameManager.cs:413>), [Assets/_Scripts/GameManager.cs:435](<C:/Users/Erede/OneDrive/Masaüstü/TrEnMemoryGame/TrEnMemoryGame/Assets/_Scripts/GameManager.cs:435>)

### 51. [P2] Oyun kuralları, görünüm ve kayıt aynı yöneticilerde toplanmış

- [ ] **Tür / alan:** Eksik · Mimari
- **Kanıt ve etkisi:** GameManager 1090 satırda deste, animasyon, skor, kayıt ve yedi jokeri yönetiyor; manuel/AI/HalfOpen eşleştirme mantığı tekrarlanıyor. Menüde iki aktif yönetici ve farklı satın alma yolları var; kullanılmayan eski joker API'ları sahnede null referanslara dayanıyor.
- **Tamamlama önerisi:** GameSession/MatchResolver, JokerService, Wallet/Inventory, Save/Profile ve UI sorumluluklarını ayır; ürün/kategori/mod kimlikleri ve tek eşleştirme sonucunu paylaş.
- **Kaynak:** [Assets/_Scripts/GameManager.cs:9](<C:/Users/Erede/OneDrive/Masaüstü/TrEnMemoryGame/TrEnMemoryGame/Assets/_Scripts/GameManager.cs:9>), [Assets/_Scripts/GameManager.cs:845](<C:/Users/Erede/OneDrive/Masaüstü/TrEnMemoryGame/TrEnMemoryGame/Assets/_Scripts/GameManager.cs:845>), [Assets/_Scripts/UI/MainMenuUIManager.cs:8](<C:/Users/Erede/OneDrive/Masaüstü/TrEnMemoryGame/TrEnMemoryGame/Assets/_Scripts/UI/MainMenuUIManager.cs:8>), [Assets/_Scripts/MenuManager.cs:5](<C:/Users/Erede/OneDrive/Masaüstü/TrEnMemoryGame/TrEnMemoryGame/Assets/_Scripts/MenuManager.cs:5>)

### 52. [P1] Proje için oyun mantığı testleri ve tekrarlanabilir yayın kontrolü yok

- [ ] **Tür / alan:** Eksik · Doğrulama
- **Kanıt ve etkisi:** Unity Test Framework paketi var; Assets içinde projeye ait test, test asmdef'i ve otomatik derleme doğrulaması bulunmuyor. İnceleme sırasında canlı Play Mode veya oyuncu build'i çalıştırılmadı.
- **Tamamlama önerisi:** Önce kritik davranışlara odaklan: bitiş tek sefer, joker/çift sayısı, altın işlemi, hesap izolasyonu, başarım ödülü; ardından üç sahneli smoke test ve oyuncu build kontrolü ekle.
- **Kaynak:** [Packages/manifest.json:12](<C:/Users/Erede/OneDrive/Masaüstü/TrEnMemoryGame/TrEnMemoryGame/Packages/manifest.json:12>), [Assets/_Scripts/GameManager.cs:743](<C:/Users/Erede/OneDrive/Masaüstü/TrEnMemoryGame/TrEnMemoryGame/Assets/_Scripts/GameManager.cs:743>), [Assets/_Scripts/UI/AchievementManager.cs:114](<C:/Users/Erede/OneDrive/Masaüstü/TrEnMemoryGame/TrEnMemoryGame/Assets/_Scripts/UI/AchievementManager.cs:114>)

### 53. [P2] Unity MCP paketi bu bilgisayardaki Downloads yoluna bağlı

- [ ] **Tür / alan:** Eksik · Taşınabilirlik
- **Kanıt ve etkisi:** manifest.json com.coplaydev.unity-mcp için mutlak file:C:/Users/Erede/Downloads/... yolu içeriyor. Proje başka bilgisayara/CI'a taşınınca bu konum bulunmayabilir.
- **Tamamlama önerisi:** Paketi sabit sürümlü taşınabilir bir kaynağa veya repo içi göreli konuma bağla; geliştirici aracını yayın bağımlılıklarından ayır.
- **Kaynak:** [Packages/manifest.json:3](<C:/Users/Erede/OneDrive/Masaüstü/TrEnMemoryGame/TrEnMemoryGame/Packages/manifest.json:3>)

### 54. [P2] Proje ve dış sarmalayıcıda sürüm kontrolü/ignore dosyası görünmüyor

- [ ] **Tür / alan:** Eksik · Proje düzeni
- **Kanıt ve etkisi:** Çalışma klasöründe ve bir üst proje sarmalayıcısında .git/.gitignore görünmüyor. Library, Temp, obj, Logs ve .vs gibi üretilen klasörler mevcut; bunlar kaynak yedeğinin parçası olmamalı. Harici yedekleme durumu incelenmedi.
- **Tamamlama önerisi:** Git veya mevcut sürüm kontrol düzenini kur; Assets/Packages/ProjectSettings ve .meta dosyalarını koru, üretilen dosyaları hariç tut.
- **Kaynak:** [Packages/manifest.json:1](<C:/Users/Erede/OneDrive/Masaüstü/TrEnMemoryGame/TrEnMemoryGame/Packages/manifest.json:1>), [ProjectSettings/ProjectVersion.txt:1](<C:/Users/Erede/OneDrive/Masaüstü/TrEnMemoryGame/TrEnMemoryGame/ProjectSettings/ProjectVersion.txt:1>)

### 55. [P2] Ürün kimliği ve hedef platform ayarları tamamlanmalı

- [ ] **Tür / alan:** Eksik · Yayın
- **Kanıt ve etkisi:** companyName=DefaultCompany; Standalone applicationIdentifier=com.DefaultCompany.2DProject. Dikey mobil arayüz var, ancak platforma özel yayın hedefi/kimliği ve cihaz doğrulaması raporlanmış değil. Android mimari maskesi 1; hedef mağaza gereksinimleri ayrıca doğrulanmalı.
- **Tamamlama önerisi:** Hedef platformu belirle; ürün kimliği, ikonlar, yön, imzalama ve mimari ayarlarını o hedef için tamamla. Güncel mağaza uyumluluğunu yayın aşamasında resmi kaynaklardan doğrula.
- **Kaynak:** [ProjectSettings/ProjectSettings.asset:15](<C:/Users/Erede/OneDrive/Masaüstü/TrEnMemoryGame/TrEnMemoryGame/ProjectSettings/ProjectSettings.asset:15>), [ProjectSettings/ProjectSettings.asset:165](<C:/Users/Erede/OneDrive/Masaüstü/TrEnMemoryGame/TrEnMemoryGame/ProjectSettings/ProjectSettings.asset:165>), [ProjectSettings/ProjectSettings.asset:266](<C:/Users/Erede/OneDrive/Masaüstü/TrEnMemoryGame/TrEnMemoryGame/ProjectSettings/ProjectSettings.asset:266>)

### 56. [P2] Ayarlar, ses ve ilk kullanım rehberi henüz tamamlanmış değil

- [ ] **Tür / alan:** İyileştirme · Tamamlanacak ürün işleri
- **Kanıt ve etkisi:** SettingsPanel sahnede hesap metni ve çıkış içeriğiyle sınırlı. Proje kodunda ses/müzik/titreşim ayar yöneticisi, ses oynatma akışı ve öğretici bulunmuyor; Assets'te ses dosyası tespit edilmedi. Bunlar oynanabilir çekirdek için zorunlu değil, ürün kapsamı kararı.
- **Tamamlama önerisi:** Kısa bir ilk oyun rehberi ve joker açıklamaları ekle; ses/müzik/titreşim tercihlerini içerik hazır olduğunda bağla. Renk dışında seçim göstergesi ve okunabilir dokunma alanlarını cihazda kontrol et.
- **Kaynak:** [Assets/Scenes/MenuScene.unity:10030](<C:/Users/Erede/OneDrive/Masaüstü/TrEnMemoryGame/TrEnMemoryGame/Assets/Scenes/MenuScene.unity:10030>), [Assets/_Scripts/UI/MainMenuUIManager.cs:626](<C:/Users/Erede/OneDrive/Masaüstü/TrEnMemoryGame/TrEnMemoryGame/Assets/_Scripts/UI/MainMenuUIManager.cs:626>)

## Önerilen uygulama sırası

1. **Derlenebilir temel:** #01'i düzelt; hedef platformda ilk oyuncu derlemesini al.
2. **Oyun bütünlüğü:** #03–08, #23–24, #50–51. Tek bitiş, tek eşleştirme yolu ve güvenli joker işlemleri oluştur.
3. **Profil ve ekonomi:** #02, #17–20, #29–31, #35–41. Tek cüzdan/envanter/kayıt otoritesi kur; ürünün gerçek teslimini tamamla.
4. **Başarımlar ve rekabet:** #09–16, #25–28. Kimlikleri, ilerleme olaylarını, skor koşullarını ve ödülleri netleştir.
5. **İçerik ve deneyim:** #21–22, #32–34, #42–49, #56. Dil seviyesi, içerik, geri bildirim ve öğrenme akışını tamamla.
6. **Yayın disiplini:** #52–55. Temel testleri, taşınabilir bağımlılıkları ve sürüm kontrolünü kur; hedef cihazda doğrula.

## Düzeltmelerden sonra çalıştırılacak kabul senaryoları

- [ ] LoginScene → kayıt → giriş → menü → üç oyun modu → sonuç → tekrar/menü akışı.
- [ ] Aynı cihazda iki hesap: altın, envanter, XP, seviye, başarımlar ve rekor birbirine karışmıyor.
- [ ] 100 altınla açılış → 50 altın başarım ödülü → 50 altın joker: bakiye ve üst gösterge 100; joker yalnızca 1 artıyor.
- [ ] Her ürün: stok/bakiye yetersizliğinde değişiklik yok; başarılı ödemede tek teslim; sandık ödülü kayıtlı.
- [ ] Her üç modda 12/16/20 kart; tüm kartlar iki taraftan bir çift oluşturuyor; bir çift iki kez sayılmıyor.
- [ ] Son eşleşme beklerken süre dolması: tek sonuç, tek XP ve tek oyun sayacı artışı.
- [ ] Eşleştirme beklerken joker/yarı açık kart tıklama; dağıtım sırasında ve oyun sonrasında joker denemesi.
- [ ] Memory + Hint + AI/HalfOpen/Risk kombinasyonları; uygun hedef yokken stok düşmüyor.
- [ ] 2x skor açıkken tur tamamlama; üst üste 2x kullanma; zaman aşımı/tur geçişi sonrası beklenen çarpan.
- [ ] Risk kullanırken yalnızca tek çift kalması: yeni desteye veya bitmiş oyuna ikinci işlem sızmıyor.
- [ ] Her başarım hedefi ve bağımsız ödül talebi; aynı sayaçtan beslenen iki başarımın ödülleri ayrı alınabiliyor.
- [ ] Google/şifre sıfırlama ya tamamlanmış çalışıyor ya desteklenmediği açıkça gösteriliyor.
- [ ] Eksik/bozuk kategori, yetersiz kelime, bozuk kullanıcı dosyası, dosya yazma hatası: anlaşılır hata ve veri korunması.
- [ ] Hızlı aç/kapa/geri/çık ve arka plana alma; bekleyen animasyon/işlem yanlış sahneyi değiştirmiyor.
- [ ] Hedeflenen cihazlarda farklı oran, çentik, yön, klavye ve uzun Türkçe/İngilizce metinler.
- [ ] Editörden bağımsız oyuncu derlemesi; hile tuşları kapalı, paketler başka makinede çözümleniyor.

## Teknik dayanak

- Unity 2022.3, editör kodunu oyuncu çalışma zamanından ayrı tutar: [Special folder names](https://docs.unity3d.com/2022.3/Documentation/Manual/SpecialFolders.html). #01'deki derleme riski bu ayrım ve projedeki korumasız çağrıdan çıkarılmıştır; build çalıştırılmış değildir.
- Unity, PlayerPrefs'in şifrelenmeden yerelde tutulduğunu belirtir: [PlayerPrefs](https://docs.unity3d.com/2022.3/Documentation/ScriptReference/PlayerPrefs.html). Yerel kayıtları gerçek sunucu doğrulaması veya güvenli oturum yerine kullanmamak gerekir (#29–30).

