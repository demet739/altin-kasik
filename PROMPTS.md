# Yapay Zeka Prompt ve Süreç Günlüğü

Bu dosyada proje geliştirme sürecinde kullanılan en kritik promptlar, Antigravity slash komutları (`/plan`, `/agent`, `/teamwork`), üretilen çıktıların özeti ve yapılan manuel düzeltmeler kayıt altına alınmıştır.

## Prompt 1: Çoklu Ajan ve Mimari Kurulumu (`/teamwork`)
- **Kullanılan Komut:** `/teamwork`
- **Prompt (Birebir Metin):**
  > yemeksitesiprojem için AGENTS.md, agents/, skills/ ve rules/ dosyalarına birebir uyarak gelişmiş bir "Türk Mutfağı Tarif, Kalori Takip ve Akıllı Mutfak Asistanı" web uygulaması geliştir. N-Tier / Katmanlı Mimari (Entity, DataAccess, Business, API), Generic Repository, Dependency Injection, ASP.NET Core Identity (Admin/User rolleri), Code-First Migration, Seed Data, DTO, FluentValidation, Global Exception Handling, Swagger/OpenAPI ve en az 3 xUnit birim testi içermeli. Frontend yalnızca RESTful API üzerinden haberleşmeli ve responsive olmalı. Özellikler: Tarif Kataloğu & Arama, Dolabımda Ne Var (malzeme seçimine göre yemek önerici), Eksik Malzeme / Alışveriş Not Defteri, Mutfak Ölçü Dönüştürücü, Mutfak Zamanlayıcısı, Puan/Yorum, Günlük Kalori Takipçisi ve Admin Yönetim Paneli.
- **Üretilen Çıktı Özeti:** (Antigravity'nin ürettiği katmanları ve ekranları buraya 2-3 cümleyle yazacaksın.)
- **Manuel Müdahaleler / Düzeltmeler:** (Kendi elle düzelttiğin bir hata veya tasarım değişikliği varsa buraya yazacaksın.)

## Prompt 2: (Sonraki Kullanacağın Prompt - Örn. `/plan` veya `/agent`)
- **Kullanılan Komut:** `/plan`
- **Prompt (Birebir Metin):**
  > (Buraya kullandığın diğer promptu birebir yapıştır)
- **Üretilen Çıktı Özeti:** 
- **Manuel Müdahaleler / Düzeltmeler:** 

## Prompt 3: Kod Denetimi ve İyileştirme (`/grill-me` veya `/agent`)
- **Kullanılan Komut:** `/agent`
- **Prompt (Birebir Metin):**
  > (Buraya kalite-tadimcisi ajanıyla yaptırdığın denetim veya hata düzeltme promptunu yapıştır)
- **Üretilen Çıktı Özeti:** 
- **Manuel Müdahaleler / Düzeltmeler:**
/agent
Frontend ve Seed Data üzerinde şu 3 güncellemeyi yap:

1. RENK PALETİ VE MARKA (Şampanya Tonları):
- Sitedeki tüm pembe tonlarını zarif, sıcak şampanya / krem / soft altın tonlarıyla değiştir:
  * Arka plan: çok açık sıcak krem/fildişi (#FAF7F2)
  * Kart ve yüzeyler: saf beyaz (#FFFFFF) ve açık şampanya vurgusu (#F2E8DC)
  * Ana vurgu / buton rengi: şampanya bronz / sıcak taupe-altın (#A68966 veya #9A7B56), hover durumu (#856846)
  * Metinler: koyu espresso/füme (#2C2621)
- "Pembe Mutfak" adını da konsepte uygun olarak "Şampanya Mutfak" veya "Zarif Mutfak" şeklinde güncelle (sayfa başlığı <title> ve logo dahil).

2. GERÇEK YEMEK FOTOĞRAFLARI:
- Şu an tarif kartlarında fotoğraf yerine yuvarlak harf (E, F, H) görünüyor. Tüm Seed Data tariflerine ve kart bileşenlerine gerçek, yüksek kaliteli yemek görselleri ekle (assets/ klasörüne yerel görseller ekleyerek veya güvenilir ücretsiz yemek fotoğrafı URL'leriyle).
- Resim yüklenemezse yine düzgün bir yedek (fallback) görsel görünsün ve kartlarda `object-fit: cover` ile taşma olmadan hizalansın.

3. ADIM ADIM TARİF GEÇİŞİ (İleri / Önceki Adım Butonları):
- Tarif detay sayfasındaki yapılış adımlarını alt alta düz liste yerine etkileşimli bir adım sihirbazı (stepper) haline getir.
- Aynı anda sadece aktif adım büyük ve okunaklı görünsün; üstte "Adım 1 / 5" şeklinde ilerleme bilgisi/çubuğu yer alsın.
- Altında "Önceki Adım" ve "Sonraki Adım" (son adımda "Tarifi Tamamla") butonları olsun; kullanıcı adımlar arasında ileri ve geri rahatça geçebilsin.