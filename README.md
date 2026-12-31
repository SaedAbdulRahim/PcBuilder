# PcBuilder — Teknik Servis ve Yapay Zeka Destekli Sistem Toplama Otomasyonu

[![.NET 10](https://img.shields.io/badge/.NET-10.0%20LTS-512BD4?logo=dotnet&logoColor=white)](https://dotnet.microsoft.com/)
[![DevExpress v26.2](https://img.shields.io/badge/DevExpress%20WinForms-v26.2%20(WXI)-FF7200)](https://www.devexpress.com/products/net/controls/winforms/)
[![EF Core 10](https://img.shields.io/badge/EF%20Core-10.0-512BD4)](https://learn.microsoft.com/en-us/ef/core/)
[![PostgreSQL](https://img.shields.io/badge/PostgreSQL-16%2B%20%2F%2017-336791?logo=postgresql&logoColor=white)](https://www.postgresql.org/)
[![Gemini API](https://img.shields.io/badge/Google%20Gemini-gemini--3.5--flash--lite-4285F4?logo=google&logoColor=white)](https://ai.google.dev/)
[![Tests: 31 Passed](https://img.shields.io/badge/Tests-31%20Passed%20(xUnit)-22C55E)](PcBuilder.Tests/)

**PcBuilder**, bilgisayar teknik servis işletmelerinin cihaz kabul, arıza tespiti, durum iş akışı, atomik yedek parça stok düşümü ve A4 servis fişi raporlama süreçlerini; **Strategy Pattern** tabanlı canlı donanım uyumluluk motoru ve **Google Gemini API** destekli özel PC sistem toplama sihirbazı ile tek bir kurumsal masaüstü uygulamasında birleştiren otomasyon yazılımıdır.

> **Akademik Bilgi:** Fırat Üniversitesi, Teknoloji Fakültesi, Yazılım Mühendisliği Bölümü — **YMH219 Nesne Tabanlı Programlama** Dersi Proje Uygulaması  
> **Geliştiren:** `260541332` Saed ABDUL RAHIM — **Aralık 2026**  
> **Proje Raporu:** [docs/RAPOR.md](docs/RAPOR.md) | [docs/PcBuilder_Rapor.docx](docs/PcBuilder_Rapor.docx)

---

## Öne Çıkan Özellikler

- **Gösterge Paneli ve Modern WXI Kabuk (`MainForm` & `DashboardView`):**
  - 4 adet canlı KPI kartı (*Açık Servisler*, *Hazır Cihazlar*, *Toplam Müşteri*, *Kritik Stok*), durum rozetli son servis kayıtları tablosu ve *Servis Durum Dağılımı* halka grafiği (`ChartControl` Doughnut).
  - DevExpress v26.2 `FluentDesignForm` ve üst çubuktan tek tıkla **WXI Açık (`WXI.Default`) / Karanlık (`WXI.Darkness`)** tema geçişi.
- **Müşteriler & Cihazlar (`CustomersView`):**
  - *Master-Detail* yapıda müşteri ve cihaz (`Desktop`, `Laptop`, `Monitor`, `Other`) yönetimi, benzersiz seri numarası kontrolü ve `DXErrorProvider` doğrulaması.
  - Veri bütünlüğü için *Soft Delete* (`IsActive = false`) ve açık servis kaydı bulunan müşteri/cihazların silinmesini engelleyen iş kuralı koruması.
- **Teknik Servis İş Akışı (`RepairTicketsView`):**
  - `TicketStatusWorkflow` ile 7 durumlu deterministik **State Machine** (`Received`, `Diagnosing`, `WaitingForPart`, `Repairing`, `Ready`, `Delivered`, `Cancelled`) ve her geçişte otomatik `TicketStatusLog` denetim kaydı.
  - `UnitOfWork` veritabanı hareketleri içinde atomik stok düşümü (`AddPartToTicketAsync`), parça çıkarma iadesi ve servis iptalinde tüketilen tüm yedek parçaların stoğa otomatik iadesi.
- **Parça Stok ve Envanter (`PartsInventoryView`):**
  - `HardwarePart` soyut sınıfından türeyen 7 donanım kategorisi (`Cpu`, `Gpu`, `Motherboard`, `Ram`, `Storage`, `PowerSupply`, `PcCase`) için EF Core **TPH** yönetimi ve çok biçimli `GetSpecSummary()` teknik özeti.
  - Kritik stok (`StockQuantity <= 3`) satır vurgusu, kategoriye göre dinamik alan değiştiren `PartEditDialog`, hızlı stok giriş/çıkış ve tek tıkla **Excel (`.xlsx`) / PDF** dışa aktarım.
- **PC Sistem Toplama Sihirbazı (`PcBuilderView`):**
  - **Strategy Pattern** (`ICompatibilityRule`) ile 4 canlı donanım uyumluluk kuralı: `SocketMatchRule`, `RamTypeMatchRule`, `PsuWattageRule` (`CPU TDP + GPU TDP + 150W` payı) ve `FormFactorRule`.
  - Uyumsuz konfigürasyonların kaydını engelleyen doğrulama ve *Kayıtlı Sistemler* sekmesi.
- **Hibrit Yapay Zeka (`GeminiAiService` + `OfflineAiFallbackService`):**
  - **AI Sistem Toplama Danışmanı**, **AI Arıza Ön Teşhisi** (tek tıkla `DiagnosisNotes` aktarımı) ve **AI Müşteri SMS / WhatsApp Mesaj Taslağı** (panoya kopyalama).
  - API anahtarı eksikliğinde, ağ kesintisinde veya zaman aşımında hiçbir hata fırlatmadan deterministik `OfflineAiFallbackService` kural motoruna otomatik geçiş.
- **A4 Servis Kabul / Teslim Fişi (`ServiceReceiptReport`):**
  - DevExpress `XtraReport` ile üretilen resmi A4 servis kabul/teslim fişi baskı önizleme, yazdırma ve PDF çıktısı.

---

## Ekran Görüntüleri

| Gösterge Paneli — WXI Açık Tema | Gösterge Paneli — WXI Karanlık Mod |
| :---: | :---: |
| ![Gösterge Paneli Açık Tema](docs/images/01_dashboard_light.png) | ![Gösterge Paneli Karanlık Mod](docs/images/02_dashboard_dark.png) |

| Teknik Servis Yönetimi | AI Arıza Ön Teşhisi |
| :---: | :---: |
| ![Teknik Servis Yönetimi](docs/images/06_repair_tickets_view.png) | ![AI Arıza Ön Teşhisi](docs/images/10_ai_fault_triage_dialog.png) |

| PC Toplama — Tam Uyumlu Sistem | PC Toplama — Uyumsuzluk Tespiti (Strategy Pattern) |
| :---: | :---: |
| ![PC Toplama Tam Uyumlu](docs/images/15_pc_builder_compatible.png) | ![PC Toplama Uyumsuz](docs/images/16_pc_builder_incompatible.png) |

| Parça Stok & Envanter (Kritik Stok Vurgusu) | A4 Servis Kabul / Teslim Fişi (`XtraReport`) |
| :---: | :---: |
| ![Parça Stok ve Envanter](docs/images/12_parts_inventory_view.png) | ![Servis Kabul ve Teslim Fişi](docs/images/receipt_preview.png) |

<details>
<summary><strong>Diğer Diyaloglar, Ekranlar ve Kurulum Sihirbazı Görüntüleri (18 Görsel)</strong></summary>

| Müşteriler & Cihazlar | Müşteri Ekle / Düzenle |
| :---: | :---: |
| ![Müşteriler ve Cihazlar](docs/images/03_customers_devices.png) | ![Müşteri Ekle Düzenle](docs/images/04_customer_edit_dialog.png) |

| Cihaz Ekle / Düzenle | Yeni Servis Kaydı |
| :---: | :---: |
| ![Cihaz Ekle](docs/images/05_device_edit_dialog.png) | ![Yeni Servis Kaydı](docs/images/07_ticket_create_dialog.png) |

| Servis Durumu Güncelle | Servis Kaydına Parça Ekle |
| :---: | :---: |
| ![Servis Durumu Güncelle](docs/images/08_ticket_status_dialog.png) | ![Parça Ekle](docs/images/09_ticket_part_add_dialog.png) |

| AI Müşteri SMS / WhatsApp Taslağı | Dinamik Donanım Parçası Formu |
| :---: | :---: |
| ![Müşteri Mesajı](docs/images/11_customer_message_dialog.png) | ![Parça Ekle Düzenle](docs/images/13_part_edit_dialog.png) |

| Hızlı Stok Güncelleme | AI Sistem Toplama Danışmanı |
| :---: | :---: |
| ![Hızlı Stok Güncelleme](docs/images/14_part_stock_adjust_dialog.png) | ![AI Sistem Danışmanı](docs/images/17_ai_build_advisor_dialog.png) |

| PC Sistemi Kaydet | Kayıtlı PC Sistemleri |
| :---: | :---: |
| ![Sistem Kaydet](docs/images/18_build_save_dialog.png) | ![Kayıtlı Sistemler](docs/images/19_pc_builder_saved_builds.png) |

| Envanter Excel / PDF Çıktısı | Kurulum Sihirbazı — Hoş Geldiniz |
| :---: | :---: |
| ![Envanter Excel Çıktısı](docs/images/inventory_export_excel.png) | ![Kurulum Adım 1](docs/images/setup_01.png) |

| Kurulum — Hedef Klasör | Kurulum — Ek Görevler |
| :---: | :---: |
| ![Kurulum Adım 2](docs/images/setup_02.png) | ![Kurulum Adım 3](docs/images/setup_03.png) |

| Kurulum — Yükleniyor | Kurulum — Tamamlandı |
| :---: | :---: |
| ![Kurulum Adım 4](docs/images/setup_04.png) | ![Kurulum Adım 5](docs/images/setup_05.png) |

</details>

---

## Mimari & Diyagramlar

Proje, tek yönlü bağımlılık kuralına (`UI → Business → DataAccess → Entities`) sahip **4 katmanlı mimari** ve bağımsız **xUnit** test projesi üzerine kurulmuştur:

```text
PcBuilder.sln
├── PcBuilder.Entities     # BaseEntity, Person & HardwarePart soyut sınıfları, 7 TPH donanım alt sınıfı, domain modelleri
├── PcBuilder.DataAccess   # EF Core 10 AppDbContext, PostgreSQL (Npgsql), Fluent API TPH eşlemeleri, EfRepository<T>, UnitOfWork, DbSeeder
├── PcBuilder.Business     # ServiceResult<T>, iş servisleri, TicketStatusWorkflow, 4 Strategy kuralı, GeminiAiService + OfflineAiFallbackService
├── PcBuilder.UI           # WinForms + DevExpress v26.2 (WXI Light/Dark), MainForm, 5 görünüm, 11 diyalog, XtraReport servis fişi
├── PcBuilder.Tests        # 31 adet xUnit birim testi (uyumluluk, stok kapsülleme, durum makinesi, çevrimdışı AI yedekleme)
├── installer/             # Inno Setup kurulum betiği (PcBuilder.iss)
└── docs/                  # YMH219 proje raporu, diyagram kaynakları, print-kalite PNG'ler ve örnek PDF/Excel çıktıları
```

### Nesne Tabanlı Programlama (OOP) Öne Çıkanları
- **TPH (Table-Per-Hierarchy):** `Person` (`Customer`, `Technician`) ve `HardwarePart` (7 donanım alt sınıfı) kalıtım hiyerarşileri EF Core Fluent API ile `PersonType` ve `PartType` ayırıcı sütunları üzerinden PostgreSQL tablolarına eşlenir.
- **Kapsülleme (Encapsulation):** `HardwarePart.StockQuantity` özelliği `private set` ile korunur; stok yalnızca doğrulamalı `IncreaseStock()` ve `DecreaseStock()` metotlarıyla güncellenir.
- **Çok Biçimlilik (Polymorphism):** Her kişi alt sınıfı `GetDisplaySummary()`, her donanım alt sınıfı ise `GetSpecSummary()` metodunu kendi özelliklerine göre ezer (*override*).
- **Strategy Pattern:** `ICompatibilityRule` arayüzünü gerçekleyen 4 bağımsız kural sınıfı `CompatibilityChecker` tarafından yürütülür; yeni kurallar mevcut kodu değiştirmeden (OCP) eklenebilir.
- **Asenkron Kapsam Güvenliği (`IServiceScopeFactory`):** WinForms arayüzünde her asenkron veritabanı işleminde izole DI kapsamı oluşturularak eşzamanlı `DbContext` çakışmaları önlenir.

### Veritabanı ER Diyagramı (PostgreSQL / EF Core)

![Veritabanı ER Diyagramı](docs/images/diagrams/07_er_diagram.png)

### Tüm Proje Diyagramları

| Diyagram | Açıklama | Görsel |
| :--- | :--- | :---: |
| **Gantt İş Akışı** | 8 haftalık Güz 2026 geliştirme takvimi | [01_gantt.png](docs/images/diagrams/01_gantt.png) |
| **UML Sınıf — Çekirdek Varlıklar** | `BaseEntity`, `Person`, `Device`, `RepairTicket`, `SystemBuild` | [02a_class_entities_core.png](docs/images/diagrams/02a_class_entities_core.png) |
| **UML Sınıf — Donanım TPH** | `HardwarePart` ve 7 donanım alt sınıfı | [02b_class_hardware_tph.png](docs/images/diagrams/02b_class_hardware_tph.png) |
| **UML Sınıf — Strategy & AI** | `ICompatibilityRule` (4 kural) ve `IAiService` | [02c_class_strategy_ai.png](docs/images/diagrams/02c_class_strategy_ai.png) |
| **UML Sınıf — Servis Katmanı** | `IUnitOfWork` ve 5 uygulama servisi | [02d_class_services.png](docs/images/diagrams/02d_class_services.png) |
| **UML Aktivite — Servis Yaşam Döngüsü** | `TicketStatusWorkflow` durum makinesi akışı | [03a_activity_lifecycle.png](docs/images/diagrams/03a_activity_lifecycle.png) |
| **UML Aktivite — Stok & İptal İadesi** | Atomik parça düşümü, çıkarma ve iptal iadesi | [03b_activity_stock_cancel.png](docs/images/diagrams/03b_activity_stock_cancel.png) |
| **UML Kullanım Senaryosu** | Aktörler, `<<include>>` ve `<<extend>>` ilişkileri | [04_use_case.png](docs/images/diagrams/04_use_case.png) |
| **UML Sıralama — AI Öneri** | `GeminiAiService` ve `OfflineAiFallbackService` akışı | [05a_sequence_ai_recommend.png](docs/images/diagrams/05a_sequence_ai_recommend.png) |
| **UML Sıralama — Sistem Kaydetme** | Stok yükleme, uyumluluk kontrolü ve `SaveBuildAsync` | [05b_sequence_build_save.png](docs/images/diagrams/05b_sequence_build_save.png) |
| **UML İletişim (Etkileşim)** | AI arıza ön teşhisi ve `DiagnosisNotes` güncelleme | [06_interaction_diagram.png](docs/images/diagrams/06_interaction_diagram.png) |
| **Veritabanı ER Diyagramı** | PostgreSQL tabloları, TPH sütunları ve ilişkiler | [07_er_diagram.png](docs/images/diagrams/07_er_diagram.png) |

---

## Kurulum

### 1. Son Kullanıcı Kurulumu (`PcBuilder-Setup.exe`)

Hazır Windows kurulum sihirbazı **`PcBuilder-Setup.exe`**, proje teslim paketinde ve GitHub Releases bölümünde sunulmaktadır (kurulum betiği kaynak kodu: [installer/PcBuilder.iss](installer/PcBuilder.iss)).

1. `PcBuilder-Setup.exe` dosyasını çalıştırıp kurulum sihirbazını tamamlayın.
2. Hedef bilgisayarda yerel **PostgreSQL (`localhost:5432`)** servisinin çalıştığından ve `pcbuilder_db` veritabanının hazır olduğundan emin olun.
3. Kurulum klasöründeki `appsettings.json` dosyasını açarak yerel PostgreSQL parolanızı ve *(isteğe bağlı)* Google Gemini API anahtarınızı girin:
   ```json
   {
     "ConnectionStrings": {
       "DefaultConnection": "Host=localhost;Port=5432;Database=pcbuilder_db;Username=postgres;Password=YEREL_POSTGRES_SIFRENIZ"
     },
     "Gemini": {
       "ApiKey": "GEMINI_API_ANAHTARINIZ_VEYA_BOS_BIRAKIN",
       "Model": "gemini-3.5-flash-lite",
       "TimeoutSeconds": 20
     }
   }
   ```
4. Uygulamayı başlatın. Veritabanı boşsa `DbSeeder` ilk açılışta **42 donanım parçası**, **10 müşteri**, **3 teknisyen**, **12 cihaz**, **15 servis kaydı** ve **3 örnek PC sistemini** otomatik yükler.

### 2. Geliştirici Kurulumu

**Gereksinimler:** `.NET 10.0 SDK`, `PostgreSQL 16+`, `DevExpress WinForms v26.2` NuGet kaynağı ve *(isteğe bağlı)* Google Gemini API anahtarı.

```powershell
# 1. Depoyu klonlayın
git clone https://github.com/SaedAbdulRahim/PcBuilder.git
cd PcBuilder

# 2. Şablon yapılandırmayı kopyalayın ve yerel PostgreSQL şifrenizi / API anahtarınızı düzenleyin
Copy-Item PcBuilder.UI\appsettings.example.json PcBuilder.UI\appsettings.json

# 3. EF Core migration ile veritabanı tablolarını oluşturun
dotnet ef database update --project PcBuilder.DataAccess --startup-project PcBuilder.UI

# 4. Masaüstü uygulamasını çalıştırın
dotnet run --project PcBuilder.UI
```

---

## Testler

`PcBuilder.Tests` projesi; 4 Strategy uyumluluk kuralını, kapsüllenmiş stok sınır durumlarını, durum makinesi geçişlerini, atomik rollback/iade akışlarını ve çevrimdışı AI yedekleme motorunu doğrulayan **31 adet xUnit birim testi** (`31/31 Passed`) içerir:

```powershell
dotnet test
```

---

## Dokümantasyon & Çıktılar

- **Akademik Proje Raporu (Markdown):** [docs/RAPOR.md](docs/RAPOR.md)
- **Akademik Proje Raporu (Word / A4):** [docs/PcBuilder_Rapor.docx](docs/PcBuilder_Rapor.docx)
- **Örnek A4 Servis Kabul / Teslim Fişi (PDF):** [docs/Ornek_Servis_Fisi.pdf](docs/Ornek_Servis_Fisi.pdf)
- **Örnek Parça Stok Envanteri (PDF):** [docs/Ornek_Parca_Stok_Listesi.pdf](docs/Ornek_Parca_Stok_Listesi.pdf)
- **Örnek Parça Stok Envanteri (Excel):** [docs/Ornek_Parca_Stok_Listesi.xlsx](docs/Ornek_Parca_Stok_Listesi.xlsx)

---

## Güvenlik Notu

Yerel veritabanı bağlantı parolalarını ve Google Gemini API anahtarını barındıran `PcBuilder.UI/appsettings.json` dosyası [.gitignore](.gitignore) kuralı ile sürüm kontrolünden tamamen hariç tutulmuştur ve Git deposuna kesinlikle eklenmez. Yapılandırma şablonu olarak yalnızca gizli bilgi içermeyen [PcBuilder.UI/appsettings.example.json](PcBuilder.UI/appsettings.example.json) dosyası takip edilmektedir.
