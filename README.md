# Veteriner Kliniği Randevu ve Hasta Takip Sistemi

* **Öğrenci Numarası:** B241210024
* **Adı Soyadı:** Muhammed İpek
* **Ders Grubu:** 1-A
* **GitHub Bağlantısı:** https://github.com/Muho06/VeterinerKlinikSistemi

## Proje Hakkında
ASP.NET Core MVC (.NET 10 LTS) ve Entity Framework Core ile geliştirilmiş klinik, veteriner, evcil hayvan, aşı ve randevu yönetim uygulamasıdır. Admin (`b241210024@sakarya.edu.tr` / `sau`), Veteriner (`veteriner@sakarya.edu.tr` / `sau`) ve Üye rolleriyle çalışır; raporlama için REST API ve yapay zekâ entegrasyonu için MCP sunucusu içerir.

## Kurulum
1. `VeterinerKlinikSistemi.sln` dosyasını açın.
2. `Update-Database` ile veritabanını oluşturun.
3. Projeyi çalıştırın (`DbSeeder` rol, klinik ve varsayılan hesapları ekler).

## ER Diyagramı
```mermaid
erDiagram
    ApplicationUser ||--o{ EvcilHayvan : sahip
    ApplicationUser ||--o| Veteriner : hesap
    Klinik ||--o{ Hizmet : sunar
    Klinik ||--o{ Veteriner : calistirir
    Veteriner ||--o{ VeterinerHizmet : verir
    Hizmet ||--o{ VeterinerHizmet : atanir
    Veteriner ||--o{ VeterinerMusaitlik : saat
    EvcilHayvan ||--o{ AsiKaydi : asi
    EvcilHayvan ||--o{ Randevu : randevu
    Veteriner ||--o{ Randevu : bakar
    Hizmet ||--o{ Randevu : kapsar
```

## REST API (`/api/rapor`)
* `GET /veterinerler?uzmanlik=...`
* `GET /uygun-saatler?hizmetId=1&tarih=2026-12-21`
* `GET /asi-gecmisi/{hayvanId}`
* `GET /ciro`

Örnek cevap (`GET /api/rapor/uygun-saatler?hizmetId=1&tarih=2026-12-21`):
```json
[
  { "veterinerId": 1, "veterinerAdi": "Şahakan Gültekin", "saat": "09:00" },
  { "veterinerId": 1, "veterinerAdi": "Şahakan Gültekin", "saat": "09:30" }
]
```

## MCP Araçları (`/mcp`)
`IRandevuService` üzerinden çalışan 3 araç bulunur: `uygun_saatler`, `asi_takvimi` ve `randevu_olustur` (veri yazan araç; yetki ve sahiplik kontrolü vardır).

![MCP Aşı Takvimi](screenshots/06.png)
![MCP Randevu Oluştur](screenshots/07.png)
![MCP Uygun Saatler](screenshots/08.png)

## Ekran Görüntüleri
![Genel Bakış](screenshots/01.png)
![Veteriner Yönetimi](screenshots/02.png)
![Evcil Hayvanlar](screenshots/03.png)
![Aşı Kayıtları](screenshots/04.png)
![Randevular](screenshots/05.png)
