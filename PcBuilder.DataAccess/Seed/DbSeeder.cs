using Microsoft.EntityFrameworkCore;
using PcBuilder.DataAccess.Context;
using PcBuilder.Entities.Entities;
using PcBuilder.Entities.Entities.Hardware;
using PcBuilder.Entities.Enums;

namespace PcBuilder.DataAccess.Seed;

/// <summary>
/// Idempotent database seeder populating realistic Turkish-market PC hardware, customers, technicians,
/// devices, repair tickets (with parts and status audit logs), and sample PC builds when the database is empty.
/// </summary>
public static class DbSeeder
{
    public static async Task SeedAsync(AppDbContext context, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(context);

        var hasParts = await context.HardwareParts.AnyAsync(cancellationToken);
        var hasPeople = await context.People.AnyAsync(cancellationToken);
        if (hasParts || hasPeople)
        {
            return;
        }

        await using var transaction = await context.Database.BeginTransactionAsync(cancellationToken);

        var baseTime = DateTime.UtcNow.AddDays(-25);

        // 1. Hardware Parts (42 items across all 7 categories, including low-stock items <= 3)
        var cpus = new List<Cpu>
        {
            new("Ryzen 5 7600", "AMD", 7850m, 8, "AM5", 6, 65),
            new("Ryzen 7 7800X3D", "AMD", 16950m, 2, "AM5", 8, 120), // Low stock (2)
            new("Ryzen 9 9950X", "AMD", 26400m, 4, "AM5", 16, 170),
            new("Core i5-13400F", "Intel", 5650m, 11, "LGA1700", 10, 65),
            new("Core i5-14600K", "Intel", 11250m, 6, "LGA1700", 14, 125),
            new("Core i7-14700K", "Intel", 16200m, 3, "LGA1700", 20, 125) // Low stock (3)
        };

        var gpus = new List<Gpu>
        {
            new("Dual GeForce RTX 4060 OC", "ASUS", 13400m, 9, 8, 115),
            new("Gaming X Slim GeForce RTX 4070 Super", "MSI", 28900m, 5, 12, 220),
            new("Gaming OC GeForce RTX 4080 Super", "Gigabyte", 48500m, 1, 16, 320), // Low stock (1)
            new("Pulse Radeon RX 7700 XT", "Sapphire", 18750m, 6, 12, 245),
            new("Nitro+ Radeon RX 7800 XT", "Sapphire", 23600m, 4, 16, 263),
            new("TUF Gaming Radeon RX 7900 XTX", "ASUS", 43900m, 2, 24, 355) // Low stock (2)
        };

        var motherboards = new List<Motherboard>
        {
            new("PRO B650M-P", "MSI", 5450m, 10, "AM5", "DDR5", "Micro-ATX"),
            new("TUF Gaming B650-PLUS WIFI", "ASUS", 8750m, 6, "AM5", "DDR5", "ATX"),
            new("X670E AORUS Elite AX", "Gigabyte", 13900m, 4, "AM5", "DDR5", "ATX"),
            new("PRIME H610M-K D4", "ASUS", 3250m, 12, "LGA1700", "DDR4", "Micro-ATX"),
            new("MAG B760 Tomahawk WIFI DDR4", "MSI", 7400m, 5, "LGA1700", "DDR4", "ATX"),
            new("Z790 UD AX", "Gigabyte", 9600m, 3, "LGA1700", "DDR5", "ATX") // Low stock (3)
        };

        var rams = new List<Ram>
        {
            new("Vengeance LPX 16GB (2x8GB)", "Corsair", 1650m, 15, 16, "DDR4", 3200),
            new("Fury Beast 32GB (2x16GB)", "Kingston", 3150m, 9, 32, "DDR4", 3600),
            new("Vengeance EXPO 32GB (2x16GB)", "Corsair", 4850m, 10, 32, "DDR5", 6000),
            new("Trident Z5 Neo RGB 32GB (2x16GB)", "G.Skill", 5650m, 6, 32, "DDR5", 6000),
            new("Fury Renegade 64GB (2x32GB)", "Kingston", 10400m, 2, 64, "DDR5", 6400), // Low stock (2)
            new("Pro Overclocking 16GB (2x8GB)", "Crucial", 2750m, 8, 16, "DDR5", 5600)
        };

        var storages = new List<Storage>
        {
            new("NV3 PCIe 4.0 1TB", "Kingston", 2450m, 18, 1000, "NVMe M.2"),
            new("990 PRO PCIe 4.0 1TB", "Samsung", 4350m, 7, 1000, "NVMe M.2"),
            new("990 PRO PCIe 4.0 2TB", "Samsung", 7650m, 5, 2000, "NVMe M.2"),
            new("WD Black SN850X 2TB", "Western Digital", 7250m, 4, 2000, "NVMe M.2"),
            new("BX500 500GB 2.5\"", "Crucial", 1290m, 14, 500, "SATA SSD"),
            new("Barracuda 2TB 7200RPM", "Seagate", 2350m, 6, 2000, "HDD")
        };

        var powerSupplies = new List<PowerSupply>
        {
            new("HYPER 80+ Pro 550W", "FSP", 1950m, 10, 550, "80+ Bronze"),
            new("CX650 650W", "Corsair", 2650m, 9, 650, "80+ Bronze"),
            new("MAG A750GL PCIE5 750W", "MSI", 4450m, 7, 750, "80+ Gold"),
            new("RM850e ATX 3.0 850W", "Corsair", 5750m, 6, 850, "80+ Gold"),
            new("Focus GX-1000 ATX 3.0 1000W", "Seasonic", 8450m, 2, 1000, "80+ Gold"), // Low stock (2)
            new("ROG Thor 1200P2 Gaming 1200W", "ASUS", 14900m, 1, 1200, "80+ Platinum") // Low stock (1)
        };

        var pcCases = new List<PcCase>
        {
            new("CC560 V2 Mesh", "DeepCool", 2450m, 9, "ATX, Micro-ATX, Mini-ITX"),
            new("4000D Airflow Tempered Glass", "Corsair", 4350m, 7, "ATX, Micro-ATX, Mini-ITX"),
            new("H6 Flow Dual-Chamber", "NZXT", 5450m, 5, "ATX, Micro-ATX, Mini-ITX"),
            new("Lancool 216 RGB", "Lian Li", 4850m, 6, "ATX, Micro-ATX, Mini-ITX"),
            new("Prime AP201 Tempered Glass", "ASUS", 3350m, 5, "Micro-ATX, Mini-ITX"),
            new("MasterBox NR200P SFF", "Cooler Master", 3950m, 2, "Mini-ITX") // Low stock (2)
        };

        var allParts = new List<HardwarePart>();
        allParts.AddRange(cpus);
        allParts.AddRange(gpus);
        allParts.AddRange(motherboards);
        allParts.AddRange(rams);
        allParts.AddRange(storages);
        allParts.AddRange(powerSupplies);
        allParts.AddRange(pcCases);

        await context.HardwareParts.AddRangeAsync(allParts, cancellationToken);

        // 2. Customers (10) & Technicians (3)
        var customers = new List<Customer>
        {
            new("Ahmet", "Yılmaz", "+90 532 412 88 10", "ahmet.yilmaz@ornekmail.com", "Kadıköy, İstanbul"),
            new("Zeynep", "Kaya", "+90 535 618 24 91", "zeynep.kaya@ornekmail.com", "Çankaya, Ankara"),
            new("Mehmet", "Demir", "+90 542 309 75 44", "mehmet.demir@ornekmail.com", "Karşıyaka, İzmir"),
            new("Elif", "Çelik", "+90 533 890 12 63", "elif.celik@ornekmail.com", "Nilüfer, Bursa"),
            new("Burak", "Şahin", "+90 544 215 67 38", "burak.sahin@ornekmail.com", "Beşiktaş, İstanbul"),
            new("Selin", "Öztürk", "+90 530 774 51 20", "selin.ozturk@ornekmail.com", "Muratpaşa, Antalya"),
            new("Emre", "Aydın", "+90 555 483 90 17", "emre.aydin@ornekmail.com", "Ataşehir, İstanbul"),
            new("Ayşe", "Arslan", "+90 536 941 33 82", "ayse.arslan@ornekmail.com", "Yenimahalle, Ankara"),
            new("Caner", "Koç", "+90 541 620 49 55", "caner.koc@ornekmail.com", "Bornova, İzmir"),
            new("Merve", "Polat", "+90 538 152 84 06", "merve.polat@ornekmail.com", "Tepebaşı, Eskişehir")
        };

        var technicians = new List<Technician>
        {
            new("Murat", "Aksoy", "+90 532 901 14 22", "Anakart ve BGA Onarım Uzmanı", "murat.aksoy@pcservis.com.tr"),
            new("Gökhan", "Erdoğan", "+90 533 902 38 45", "Dizüstü Bilgisayar ve Ekran Kartı Uzmanı", "gokhan.erdogan@pcservis.com.tr"),
            new("Deniz", "Yıldırım", "+90 535 903 77 19", "Sistem Toplama ve Donanım Test Uzmanı", "deniz.yildirim@pcservis.com.tr")
        };

        await context.Customers.AddRangeAsync(customers, cancellationToken);
        await context.Technicians.AddRangeAsync(technicians, cancellationToken);
        await context.SaveChangesAsync(cancellationToken);

        // 3. Devices (12 devices across the 10 customers)
        var devices = new List<Device>
        {
            new(customers[0].Id, "Monster", "Tulpar T7 V20.6", "MNST-2025-88412", DeviceType.Laptop),
            new(customers[0].Id, "LG", "UltraGear 27GP850-B", "LG27-99104-TR", DeviceType.Monitor),
            new(customers[1].Id, "ASUS", "ROG Strix G16 G614JV", "ASUS-ROG-77320", DeviceType.Laptop),
            new(customers[2].Id, "Özel Toplama", "ATX Oyun Kasası", "CUST-ATX-10451", DeviceType.Desktop),
            new(customers[3].Id, "Lenovo", "Legion 5 Pro 16ARH7H", "LNV-LEG-55218", DeviceType.Laptop),
            new(customers[4].Id, "MSI", "MAG Infinite S3", "MSI-INF-33891", DeviceType.Desktop),
            new(customers[4].Id, "APC", "Back-UPS 1200VA", "APC-UPS-60419", DeviceType.Other),
            new(customers[5].Id, "HP", "Victus 16-R1042NT", "HP-VIC-41209", DeviceType.Laptop),
            new(customers[6].Id, "Özel Toplama", "İş İstasyonu PC", "CUST-WS-20934", DeviceType.Desktop),
            new(customers[7].Id, "Dell", "XPS 15 9530", "DELL-XPS-84710", DeviceType.Laptop),
            new(customers[8].Id, "Acer", "Nitro 5 AN515-58", "ACER-NTR-67123", DeviceType.Laptop),
            new(customers[9].Id, "Samsung", "Odyssey G5 LC27G55", "SMSG-ODY-19284", DeviceType.Monitor)
        };

        await context.Devices.AddRangeAsync(devices, cancellationToken);
        await context.SaveChangesAsync(cancellationToken);

        // 4. Repair Tickets (15 tickets spanning all 7 TicketStatus values)
        var tickets = new List<RepairTicket>
        {
            // Received (2)
            new(devices[0].Id, "Oyun sırasında işlemci sıcaklığı 98 dereceye çıkıyor ve sistem aniden kapanıyor.", 1250m, technicians[1].Id)
            {
                Status = TicketStatus.Received,
                CreatedAt = baseTime.AddDays(22)
            },
            new(devices[11].Id, "Monitör DisplayPort üzerinden görüntü vermiyor, güç ışığı yanıp sönüyor.", 1800m, null)
            {
                Status = TicketStatus.Received,
                CreatedAt = baseTime.AddDays(23)
            },

            // Diagnosing (2)
            new(devices[2].Id, "Windows açılışında mavi ekran (MEMORY_MANAGEMENT) hatası veriyor.", 1500m, technicians[1].Id)
            {
                Status = TicketStatus.Diagnosing,
                DiagnosisNotes = "MemTest86 testi başlatıldı, bellek modülleri tek tek kontrol ediliyor.",
                CreatedAt = baseTime.AddDays(20)
            },
            new(devices[6].Id, "Elektrik kesintisi sonrası güç kaynağı devreye girmiyor ve sürekli uyarı sesi veriyor.", 2100m, technicians[0].Id)
            {
                Status = TicketStatus.Diagnosing,
                DiagnosisNotes = "Akü voltaj ölçümü ve inverter kartı kontrolü yapılıyor.",
                CreatedAt = baseTime.AddDays(21)
            },

            // WaitingForPart (2)
            new(devices[1].Id, "Ekranın alt kısmında yatay çizgiler oluşuyor ve 165Hz modunda titreme yapıyor.", 4200m, technicians[0].Id)
            {
                Status = TicketStatus.WaitingForPart,
                DiagnosisNotes = "T-Con sürücü entegresi arızalı tespit edildi, yedek entegre sipariş edildi.",
                CreatedAt = baseTime.AddDays(15)
            },
            new(devices[9].Id, "USB-C şarj soketi temassızlık yapıyor, batarya şarj olmuyor.", 2850m, technicians[0].Id)
            {
                Status = TicketStatus.WaitingForPart,
                DiagnosisNotes = "Anakart üzerindeki Type-C güç kontrolcüsü yanmış, parça bekleniyor.",
                CreatedAt = baseTime.AddDays(16)
            },

            // Repairing (2)
            new(devices[3].Id, "Bilgisayar güç tuşuna basıldığında fanlar dönüyor fakat ekrana görüntü gelmiyor.", 3200m, technicians[2].Id)
            {
                Status = TicketStatus.Repairing,
                DiagnosisNotes = "Eski 550W güç kaynağının 12V kanalında voltaj düşümü saptandı; yeni 650W PSU montajı yapılıyor.",
                CreatedAt = baseTime.AddDays(14)
            },
            new(devices[7].Id, "Klavyenin sol tarafındaki bazı tuşlar basmıyor ve fanlardan yüksek ses geliyor.", 1950m, technicians[1].Id)
            {
                Status = TicketStatus.Repairing,
                DiagnosisNotes = "Termal macun yenileme ve fan temizliği tamamlandı, üst kasa klavye değişimi sürüyor.",
                CreatedAt = baseTime.AddDays(17)
            },

            // Ready (3)
            new(devices[4].Id, "Cihaz çok yavaş açılıyor ve disk kullanımı sürekli %100 görünüyor.", 2950m, technicians[1].Id)
            {
                Status = TicketStatus.Ready,
                DiagnosisNotes = "Arızalı SSD yerine 1TB NVMe M.2 SSD takıldı, temiz işletim sistemi kurulumu ve testleri yapıldı.",
                FinalCost = 3150m,
                CompletedAt = baseTime.AddDays(19),
                CreatedAt = baseTime.AddDays(12)
            },
            new(devices[5].Id, "Render ve oyun yükü altında ekran kartı sürücüsü çöküyor.", 3800m, technicians[2].Id)
            {
                Status = TicketStatus.Ready,
                DiagnosisNotes = "BIOS güncellemesi yapıldı, bozuk DDR4 bellek kiti yeni 16GB kit ile değiştirildi; FurMark ve OCCT testleri başarılı.",
                FinalCost = 2450m,
                CompletedAt = baseTime.AddDays(20),
                CreatedAt = baseTime.AddDays(13)
            },
            new(devices[10].Id, "Menteşe kırılması nedeniyle ekran kapağı kapanmıyor.", 2400m, technicians[1].Id)
            {
                Status = TicketStatus.Ready,
                DiagnosisNotes = "Sağ ve sol menteşe yuvaları güçlendirildi, ekran çerçevesi onarıldı.",
                FinalCost = 2400m,
                CompletedAt = baseTime.AddDays(21),
                CreatedAt = baseTime.AddDays(15)
            },

            // Delivered (3)
            new(devices[8].Id, "Depolama alanı yetersiz ve mevcut SATA diskte bozuk sektörler mevcut.", 5100m, technicians[2].Id)
            {
                Status = TicketStatus.Delivered,
                DiagnosisNotes = "Samsung 990 PRO 1TB NVMe SSD takıldı, eski veriler eksiksiz aktarıldı.",
                FinalCost = 5150m,
                CompletedAt = baseTime.AddDays(8),
                CreatedAt = baseTime.AddDays(3)
            },
            new(devices[3].Id, "Masaüstü bilgisayarda kapasite artırımı (32GB DDR4 RAM yükseltmesi) talebi.", 3600m, technicians[2].Id)
            {
                Status = TicketStatus.Delivered,
                DiagnosisNotes = "Kingston Fury Beast 32GB DDR4 3600MHz kit montajı ve XMP profili doğrulaması yapıldı.",
                FinalCost = 3650m,
                CompletedAt = baseTime.AddDays(6),
                CreatedAt = baseTime.AddDays(2)
            },
            new(devices[0].Id, "Genel periyodik bakım, fan temizliği ve sıvı metal/termal ped yenilemesi.", 1100m, technicians[1].Id)
            {
                Status = TicketStatus.Delivered,
                DiagnosisNotes = "Soğutma bloğu temizlendi, yük altı sıcaklıklar 94 dereceden 76 dereceye düştü.",
                FinalCost = 1100m,
                CompletedAt = baseTime.AddDays(5),
                CreatedAt = baseTime.AddDays(1)
            },

            // Cancelled (1)
            new(devices[9].Id, "Sıvı teması sonrası anakartta çoklu kısa devre, cihaz hiç tepki vermiyor.", 14500m, technicians[0].Id)
            {
                Status = TicketStatus.Cancelled,
                DiagnosisNotes = "İşlemci ve PCH hattında ağır oksitlenme tespit edildi; müşteri onarım maliyetini onaylamadı.",
                CreatedAt = baseTime.AddDays(7)
            }
        };

        await context.RepairTickets.AddRangeAsync(tickets, cancellationToken);
        await context.SaveChangesAsync(cancellationToken);

        // 5. TicketParts (linking real parts used in Repairing / Ready / Delivered tickets)
        var ticketParts = new List<TicketPart>
        {
            // Ticket[6] (Repairing): Corsair CX650 PSU
            new(tickets[6].Id, powerSupplies[1].Id, 1, powerSupplies[1].Price),
            // Ticket[8] (Ready): Kingston NV3 1TB NVMe
            new(tickets[8].Id, storages[0].Id, 1, storages[0].Price),
            // Ticket[9] (Ready): Corsair Vengeance LPX 16GB DDR4
            new(tickets[9].Id, rams[0].Id, 1, rams[0].Price),
            // Ticket[11] (Delivered): Samsung 990 PRO 1TB NVMe
            new(tickets[11].Id, storages[1].Id, 1, storages[1].Price),
            // Ticket[12] (Delivered): Kingston Fury Beast 32GB DDR4
            new(tickets[12].Id, rams[1].Id, 1, rams[1].Price)
        };

        await context.TicketParts.AddRangeAsync(ticketParts, cancellationToken);

        // 6. TicketStatusLogs (audit history entries matching ticket lifecycle progressions)
        var statusLogs = new List<TicketStatusLog>
        {
            // Ticket[2] -> Diagnosing
            new(tickets[2].Id, TicketStatus.Received, TicketStatus.Diagnosing, "Arıza tespiti için bellek testine alındı.", tickets[2].CreatedAt.AddHours(3)),

            // Ticket[4] -> Diagnosing -> WaitingForPart
            new(tickets[4].Id, TicketStatus.Received, TicketStatus.Diagnosing, "Panel ve sürücü kartı incelemeye alındı.", tickets[4].CreatedAt.AddHours(2)),
            new(tickets[4].Id, TicketStatus.Diagnosing, TicketStatus.WaitingForPart, "T-Con entegresi tedarik sürecinde.", tickets[4].CreatedAt.AddDays(1)),

            // Ticket[6] -> Diagnosing -> Repairing
            new(tickets[6].Id, TicketStatus.Received, TicketStatus.Diagnosing, "Güç ve anakart testleri başlatıldı.", tickets[6].CreatedAt.AddHours(4)),
            new(tickets[6].Id, TicketStatus.Diagnosing, TicketStatus.Repairing, "Müşteri onayı alındı, 650W PSU montajına geçildi.", tickets[6].CreatedAt.AddDays(1)),

            // Ticket[8] -> Diagnosing -> Repairing -> Ready
            new(tickets[8].Id, TicketStatus.Received, TicketStatus.Diagnosing, "Disk sağlık taraması yapılıyor.", tickets[8].CreatedAt.AddHours(2)),
            new(tickets[8].Id, TicketStatus.Diagnosing, TicketStatus.Repairing, "1TB NVMe SSD değişimi ve kurulum başlatıldı.", tickets[8].CreatedAt.AddDays(2)),
            new(tickets[8].Id, TicketStatus.Repairing, TicketStatus.Ready, "Testler tamamlandı, müşteriye hazır bilgisi verildi.", tickets[8].CompletedAt),

            // Ticket[11] -> Diagnosing -> Repairing -> Ready -> Delivered
            new(tickets[11].Id, TicketStatus.Received, TicketStatus.Diagnosing, "Disk sektör analizi yapıldı.", tickets[11].CreatedAt.AddHours(3)),
            new(tickets[11].Id, TicketStatus.Diagnosing, TicketStatus.Repairing, "Samsung 990 PRO montajı ve veri klonlama yapılıyor.", tickets[11].CreatedAt.AddDays(1)),
            new(tickets[11].Id, TicketStatus.Repairing, TicketStatus.Ready, "Veri doğrulaması tamamlandı, teslime hazır.", tickets[11].CompletedAt),
            new(tickets[11].Id, TicketStatus.Ready, TicketStatus.Delivered, "Cihaz müşteriye fatura ile teslim edildi.", tickets[11].CompletedAt?.AddDays(1)),

            // Ticket[14] -> Diagnosing -> Cancelled
            new(tickets[14].Id, TicketStatus.Received, TicketStatus.Diagnosing, "Sıvı teması hasar tespiti başlatıldı.", tickets[14].CreatedAt.AddHours(5)),
            new(tickets[14].Id, TicketStatus.Diagnosing, TicketStatus.Cancelled, "Müşteri yüksek anakart değişim bedeli nedeniyle iptal istedi.", tickets[14].CreatedAt.AddDays(2))
        };

        await context.TicketStatusLogs.AddRangeAsync(statusLogs, cancellationToken);

        // 7. Sample SystemBuilds (3 compatible PC builds across entry/high-end/workstation tiers)
        var build1 = new SystemBuild(
            "1080p Fiyat/Performans Oyuncu Sistemi",
            customers[2].Id,
            isAiGenerated: false,
            notes: "LGA1700 DDR4 tabanlı dengeli 1080p yüksek FPS oyun bilgisayarı.");

        build1.BuildItems.Add(new BuildItem { HardwarePartId = cpus[3].Id, Quantity = 1, UnitPrice = cpus[3].Price });             // i5-13400F
        build1.BuildItems.Add(new BuildItem { HardwarePartId = motherboards[4].Id, Quantity = 1, UnitPrice = motherboards[4].Price }); // B760 DDR4 ATX
        build1.BuildItems.Add(new BuildItem { HardwarePartId = rams[1].Id, Quantity = 1, UnitPrice = rams[1].Price });             // 32GB DDR4
        build1.BuildItems.Add(new BuildItem { HardwarePartId = gpus[0].Id, Quantity = 1, UnitPrice = gpus[0].Price });             // RTX 4060
        build1.BuildItems.Add(new BuildItem { HardwarePartId = storages[0].Id, Quantity = 1, UnitPrice = storages[0].Price });     // Kingston NV3 1TB
        build1.BuildItems.Add(new BuildItem { HardwarePartId = powerSupplies[1].Id, Quantity = 1, UnitPrice = powerSupplies[1].Price }); // 650W
        build1.BuildItems.Add(new BuildItem { HardwarePartId = pcCases[0].Id, Quantity = 1, UnitPrice = pcCases[0].Price });       // DeepCool CC560
        build1.RecalculateTotalPrice();

        var build2 = new SystemBuild(
            "2K Ultra AM5 Yapay Zeka Önerili Oyun Sistemi",
            customers[4].Id,
            isAiGenerated: true,
            notes: "YZ Sistem Danışmanı tarafından 75.000 TL bütçe hedefiyle 1440p oyun için optimize edildi.");

        build2.BuildItems.Add(new BuildItem { HardwarePartId = cpus[1].Id, Quantity = 1, UnitPrice = cpus[1].Price });             // Ryzen 7 7800X3D
        build2.BuildItems.Add(new BuildItem { HardwarePartId = motherboards[1].Id, Quantity = 1, UnitPrice = motherboards[1].Price }); // ASUS TUF B650 ATX
        build2.BuildItems.Add(new BuildItem { HardwarePartId = rams[2].Id, Quantity = 1, UnitPrice = rams[2].Price });             // 32GB DDR5 6000
        build2.BuildItems.Add(new BuildItem { HardwarePartId = gpus[1].Id, Quantity = 1, UnitPrice = gpus[1].Price });             // RTX 4070 Super
        build2.BuildItems.Add(new BuildItem { HardwarePartId = storages[1].Id, Quantity = 1, UnitPrice = storages[1].Price });     // Samsung 990 PRO 1TB
        build2.BuildItems.Add(new BuildItem { HardwarePartId = powerSupplies[2].Id, Quantity = 1, UnitPrice = powerSupplies[2].Price }); // 750W Gold
        build2.BuildItems.Add(new BuildItem { HardwarePartId = pcCases[1].Id, Quantity = 1, UnitPrice = pcCases[1].Price });       // Corsair 4000D
        build2.RecalculateTotalPrice();

        var build3 = new SystemBuild(
            "4K İçerik Üretimi ve Render İş İstasyonu",
            customerId: null,
            isAiGenerated: false,
            notes: "Mağaza vitrin referans iş istasyonu: AM5 16 çekirdek, 64GB DDR5 ve RTX 4080 Super.");

        build3.BuildItems.Add(new BuildItem { HardwarePartId = cpus[2].Id, Quantity = 1, UnitPrice = cpus[2].Price });             // Ryzen 9 9950X
        build3.BuildItems.Add(new BuildItem { HardwarePartId = motherboards[2].Id, Quantity = 1, UnitPrice = motherboards[2].Price }); // X670E AORUS
        build3.BuildItems.Add(new BuildItem { HardwarePartId = rams[4].Id, Quantity = 1, UnitPrice = rams[4].Price });             // 64GB DDR5 6400
        build3.BuildItems.Add(new BuildItem { HardwarePartId = gpus[2].Id, Quantity = 1, UnitPrice = gpus[2].Price });             // RTX 4080 Super
        build3.BuildItems.Add(new BuildItem { HardwarePartId = storages[2].Id, Quantity = 1, UnitPrice = storages[2].Price });     // Samsung 990 PRO 2TB
        build3.BuildItems.Add(new BuildItem { HardwarePartId = powerSupplies[4].Id, Quantity = 1, UnitPrice = powerSupplies[4].Price }); // 1000W Gold
        build3.BuildItems.Add(new BuildItem { HardwarePartId = pcCases[3].Id, Quantity = 1, UnitPrice = pcCases[3].Price });       // Lian Li Lancool 216
        build3.RecalculateTotalPrice();

        await context.SystemBuilds.AddRangeAsync(new[] { build1, build2, build3 }, cancellationToken);
        await context.SaveChangesAsync(cancellationToken);

        await transaction.CommitAsync(cancellationToken);
    }
}
