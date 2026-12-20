# Database InCorp

File `ut_wms_db.sql` membuat basis data `ut_wms_db` lengkap: skema (sama dengan 8 migrasi EF Core, 13 Juli sampai 2 Oktober 2026) dan data awal sesuai skripsi.

## Cara memakai

1. Pastikan MySQL 8.0 (atau MariaDB 10.5+) berjalan di `127.0.0.1:3306`.
2. Import file ini:
   - phpMyAdmin: tab Import, pilih `ut_wms_db.sql`, Go.
   - Terminal: `mysql -u root -p < database/ut_wms_db.sql`
3. Jalankan aplikasi dengan `RunMigrations=false` (nilai bawaan). Tabel `__EFMigrationsHistory` sudah berisi kedelapan migrasi, jadi EF Core tidak membuat ulang tabel.
4. Untuk demo, jalankan dengan profil Development: `dotnet run --launch-profile http`. Connection string lokal ada di `appsettings.Development.json`.

File ini memakai `DROP TABLE IF EXISTS`, jadi mengimpornya lagi akan mengembalikan basis data ke keadaan awal.

## Isi data (sesuai Tabel 3.1 dan Subbab 4.3.4 skripsi)

| Data | Jumlah |
|---|---|
| Kategori | 7 |
| Lokasi penyimpanan | 5 |
| Produk induk | 216 (118 barang pinjam = 1.382 unit; 98 barang habis pakai dan suvenir = 4.286 unit) |
| Varian | 116 |
| Total stok | 5.668 unit |

Tabel `transactions` dan `stock_logs` kosong, jadi demo dimulai dari keadaan bersih.

## Akun demo

Kata sandi semua akun: `password`

| Surel | Peran |
|---|---|
| superadmin@wms.com | Super Admin |
| admin@wms.com | team leader infrastructure |
| pic@wms.com | pic studio |
| manager@wms.com | manager |
| si@wms.com | staff inventoris |
| user@wms.com | user (pemohon) |

## Catatan penyusunan

Data seed lama (`Data/SeedData/*.json`) berisi 222 produk, 8 kategori, dan 14 lokasi. Agar sama dengan laporan, SQL ini:

- membuang kategori ATK dan menamai ulang kategori sesuai Tabel 3.1 (Bahan makanan, Perlengkapan acara, Perlengkapan fasilitas, Suvenir, Alat musik, Elektronik, Aset dokumentasi);
- memakai 5 lokasi: Gudang, Storage Room, Makeup Room, Gudang studio, Loker infra. Produk di "Loker Pak anwari" dipindah ke "Loker infra", dan produk di "ATK" ke "Gudang";
- tidak memasukkan 6 produk (id 58 Topi Bucket, 108 Jawaban devide es impera, 150 Tas Reven, 177 Box hitam no merek, 206 ipad 10 gen 10, 217 Sports Wear). Keenamnya dipilih karena tersembunyi, duplikat, atau salah kategori, dan jumlah per kategori kini sama dengan Tabel 3.1.

`Data/SeedData/*.json` tidak diubah. Jalur `RunMigrations=true` pada `Program.cs` tetap mengisi data lama dari file JSON tersebut.
