# 🚀 Space Invaders - Terminal Oyunu

Terminal tabanlı, renkli ve giderek zorlaşan seviyeli bir Space Invaders oyunu!

## 🎮 Özellikler

- ✅ **Renkli Terminal Desteği**: Her düşman tipi farklı renklerde
- ✅ **Seviye Sistemi**: Her seviye daha zor - daha hızlı düşmanlar ve daha fazla düşman!
- ✅ **3 Tip Düşman**: T-şeklinde uzay gemileri (Yeşil, Sarı, Mor)
- ✅ **Can Sistemi**: 3 can ile oyun başlar
- ✅ **Skor Sistemi**: Farklı düşmanlar farklı puanlar verir
- ✅ **Power-Up Sistemi**: Düşman yok ettikçe güçlenen, süreli özellikler
- ✅ **Pause Menüsü**: ESC ile duraklatma
- ✅ **Smooth Hareket**: Yumuşak 60 FPS animasyon
- ✅ **Güzel UI**: Modern başlık, temiz düzen ve renkli göstergeler
- ✅ **Ses Efektleri**: macOS system sound entegrasyonu

## 🎯 Kontroller

- **← →**: Oyuncuyu hareket ettir
- **SPACE**: Ateş et
- **ESC**: Oyunu duraklat/devam et
- **Q** (pause menüsünde): Oyundan çık

## 🚀 Çalıştırma

```bash
cd SpaceInvaders
dotnet run
```

veya

```bash
dotnet build
dotnet bin/Debug/net9.0/SpaceInvaders.dll
```

## 📊 Oyun Mekanikleri

### Seviye Sistemi
- Başlangıç: 3 satır düşman
- Her seviye yeni bir satır düşman ekler (max 5 satır)
- Düşmanlar giderek daha hızlı hareket eder (800ms → 200ms arası)
- Düşman ateş sıklığı artar (1000ms → 400ms arası)
- Düşman ateş olasılığı: %35
- Oyuncu ateş hızı sınırlıdır (200ms bekleme)

### Düşman Türleri
1. **Yeşil (◄)**: Zayıf - 10 puan
2. **Sarı (◊)**: Orta - 20 puan
3. **Mor (◈)**: Güçlü - 30 puan

### Power-Up'lar
1. **Hızlı Ateş (**)**: 2x hızlı ateş (5→2 saniye, seviye başına azalır)
2. **Kalkan ([])**: Hasar koruma (7→3 saniye, seviye başına azalır)
3. **Çift Mermi (::)**: Her atışta çift mermi (8→3 saniye, seviye başına azalır)
- Power-up şansı seviye ilerledikçe artar (%5 → %25+)
- Power-up süreleri seviye ilerledikçe azalır (her 2 seviyede -1 saniye)

### Oyun Kuralları
- Düşmanlar oyuncuya ulaşırsa oyun biter
- Düşman mermisi size isabet ederse 1 can kaybedersiniz (kalkan ile korunursunuz)
- Tüm düşmanları yok ederseniz bir sonraki seviyeye geçersiniz

## 🎨 Renkler

- **Cyan**: Oyuncu gemisi
- **Yeşil**: Zayıf düşmanlar, Çift Mermi power-up
- **Sarı**: Orta düşmanlar, Skor, Hızlı Ateş power-up
- **Mor**: Güçlü düşmanlar
- **Beyaz**: Mermiler
- **Kırmızı**: Düşman mermileri, Canlar
- **Yeşil**: Seviye
- **Cyan**: Kalkan power-up

### Ses Efektleri

- **Hero**: Oyuncu ateş sesi
- **Sosumi**: Düşman ateş sesi
- **Glass**: Düşman patlama sesi
- **Bottle**: Power-up alma sesi
- **Frog**: Oyuncu hasar alma sesi
- **Ping**: Seviye geçme sesi

## 🏆 Başarılar

- Tüm düşmanları yok et
- Yüksek skor yap
- En yüksek seviyeye ulaş!

İyi oyunlar! 🎮

