-- =====================================================================
-- InCorp (WMS United Tractors) - basis data final untuk demo sidang
-- Database : ut_wms_db   |  MySQL 8.0 / MariaDB 10.5+  |  utf8mb4
-- Skema    : sama dengan migrasi EF Core (8 migrasi, 13 Juli - 2 Oktober 2026)
-- Data     : disamakan dengan skripsi (Subbab 3.1.2, Tabel 3.1, Subbab 4.3.4)
--            7 kategori, 5 lokasi, 216 produk induk (118 pinjam = 1.382 unit,
--            98 habis pakai/suvenir = 4.286 unit), 116 varian, total 5.668 unit
-- Akun     : 6 akun demo, kata sandi semuanya: password  (BCrypt)
-- Tabel transaksi (transactions, stock_logs) sengaja kosong: demo dimulai bersih.
--
-- Cara pakai: import file ini, lalu jalankan aplikasi dengan RunMigrations=false.
--
-- Catatan penyusunan: seed lama berisi 222 produk. Enam produk berikut tidak
-- dimasukkan agar jumlah per kategori sama dengan Tabel 3.1 laporan:
--   id  58 Topi Bucket  (Suvenir)
--   id 108 Jawaban devide es impera  (Perlengkapan acara)
--   id 150 Tas Reven  (Suvenir)
--   id 177 Box hitam no merek ( Notebook + pena )  (Suvenir)
--   id 206 ipad 10 gen 10  (Aset dokumentasi)
--   id 217 Sports Wear  (Perlengkapan acara)
-- Lokasi 'Loker Pak anwari' digabung ke 'Loker infra' dan 'ATK' ke 'Gudang'.
-- =====================================================================
CREATE DATABASE IF NOT EXISTS `ut_wms_db` DEFAULT CHARACTER SET utf8mb4;
USE `ut_wms_db`;
SET NAMES utf8mb4;
SET FOREIGN_KEY_CHECKS=0;

DROP TABLE IF EXISTS `stock_logs`;
DROP TABLE IF EXISTS `transactions`;
DROP TABLE IF EXISTS `profile_requests`;
DROP TABLE IF EXISTS `product_variants`;
DROP TABLE IF EXISTS `products`;
DROP TABLE IF EXISTS `corpu_asset_assignments`;
DROP TABLE IF EXISTS `corpu_assets`;
DROP TABLE IF EXISTS `user_admin_roles`;
DROP TABLE IF EXISTS `users`;
DROP TABLE IF EXISTS `units`;
DROP TABLE IF EXISTS `password_reset_tokens`;
DROP TABLE IF EXISTS `locations`;
DROP TABLE IF EXISTS `divisions`;
DROP TABLE IF EXISTS `categories`;
DROP TABLE IF EXISTS `session_caches`;
DROP TABLE IF EXISTS `admin_roles`;
DROP TABLE IF EXISTS `DataProtectionKeys`;
DROP TABLE IF EXISTS `__EFMigrationsHistory`;

CREATE TABLE `DataProtectionKeys` (
  `Id` int NOT NULL AUTO_INCREMENT,
  `FriendlyName` longtext NULL,
  `Xml` longtext NULL,
  CONSTRAINT `PK_DataProtectionKeys` PRIMARY KEY (`Id`)
) ENGINE=InnoDB DEFAULT CHARSET=utf8mb4;

CREATE TABLE `admin_roles` (
  `Id` char(36) CHARACTER SET ascii COLLATE ascii_general_ci NOT NULL,
  `CreatedAt` datetime(6) NOT NULL,
  `CreatedBy` varchar(100) NULL,
  `Description` varchar(500) NULL,
  `IsActive` tinyint(1) NOT NULL,
  `Permissions` text NULL,
  `RoleName` varchar(255) NOT NULL,
  `UpdatedAt` datetime(6) NOT NULL,
  `UpdatedBy` varchar(100) NULL,
  CONSTRAINT `PK_admin_roles` PRIMARY KEY (`Id`)
) ENGINE=InnoDB DEFAULT CHARSET=utf8mb4;

CREATE TABLE `session_caches` (
  `Id` varchar(449) NOT NULL,
  `AbsoluteExpiration` datetime(6) NULL,
  `ExpiresAtTime` datetime(6) NOT NULL,
  `SlidingExpirationInSeconds` bigint NULL,
  `Value` longblob NOT NULL,
  CONSTRAINT `PK_session_caches` PRIMARY KEY (`Id`)
) ENGINE=InnoDB DEFAULT CHARSET=utf8mb4;

CREATE TABLE `categories` (
  `id` int NOT NULL AUTO_INCREMENT,
  `created_at` datetime(6) NOT NULL,
  `description` varchar(500) NULL,
  `name` varchar(100) NOT NULL,
  `updated_at` datetime(6) NOT NULL,
  CONSTRAINT `PK_categories` PRIMARY KEY (`id`)
) ENGINE=InnoDB DEFAULT CHARSET=utf8mb4;

CREATE TABLE `divisions` (
  `id` int NOT NULL AUTO_INCREMENT,
  `created_at` datetime(6) NOT NULL,
  `description` varchar(500) NULL,
  `name` varchar(100) NOT NULL,
  `updated_at` datetime(6) NOT NULL,
  CONSTRAINT `PK_divisions` PRIMARY KEY (`id`)
) ENGINE=InnoDB DEFAULT CHARSET=utf8mb4;

CREATE TABLE `locations` (
  `id` int NOT NULL AUTO_INCREMENT,
  `created_at` datetime(6) NOT NULL,
  `description` varchar(500) NULL,
  `name` varchar(100) NOT NULL,
  `updated_at` datetime(6) NOT NULL,
  CONSTRAINT `PK_locations` PRIMARY KEY (`id`)
) ENGINE=InnoDB DEFAULT CHARSET=utf8mb4;

CREATE TABLE `password_reset_tokens` (
  `Id` int NOT NULL AUTO_INCREMENT,
  `CreatedAt` datetime(6) NOT NULL,
  `Email` varchar(255) NOT NULL,
  `Expiration` datetime(6) NOT NULL,
  `IsUsed` tinyint(1) NOT NULL,
  `Token` varchar(64) NOT NULL,
  CONSTRAINT `PK_password_reset_tokens` PRIMARY KEY (`Id`)
) ENGINE=InnoDB DEFAULT CHARSET=utf8mb4;

CREATE TABLE `units` (
  `id` int NOT NULL AUTO_INCREMENT,
  `created_at` datetime(6) NOT NULL,
  `name` varchar(50) NOT NULL,
  `updated_at` datetime(6) NOT NULL,
  CONSTRAINT `PK_units` PRIMARY KEY (`id`)
) ENGINE=InnoDB DEFAULT CHARSET=utf8mb4;

CREATE TABLE `users` (
  `id` int NOT NULL AUTO_INCREMENT,
  `created_at` datetime(6) NOT NULL,
  `division_id` int NULL,
  `email` varchar(255) NOT NULL,
  `email_verified_at` datetime(6) NULL,
  `name` varchar(100) NOT NULL,
  `nrp` varchar(50) NULL,
  `password` varchar(255) NOT NULL,
  `poin` int NULL,
  `remember_token` varchar(100) NULL,
  `role` varchar(255) NOT NULL,
  `updated_at` datetime(6) NOT NULL,
  CONSTRAINT `PK_users` PRIMARY KEY (`id`),
  KEY `IX_users_division_id` (`division_id`),
  CONSTRAINT `FK_users_divisions_division_id` FOREIGN KEY (`division_id`) REFERENCES `divisions` (`id`) ON DELETE RESTRICT
) ENGINE=InnoDB DEFAULT CHARSET=utf8mb4;

CREATE TABLE `user_admin_roles` (
  `Id` char(36) CHARACTER SET ascii COLLATE ascii_general_ci NOT NULL,
  `AdminRoleId` char(36) CHARACTER SET ascii COLLATE ascii_general_ci NOT NULL,
  `CategoryId` int NULL,
  `CreatedAt` datetime(6) NOT NULL,
  `CreatedBy` varchar(100) NULL,
  `UserId` int NOT NULL,
  CONSTRAINT `PK_user_admin_roles` PRIMARY KEY (`Id`),
  KEY `IX_user_admin_roles_AdminRoleId` (`AdminRoleId`),
  KEY `IX_user_admin_roles_CategoryId` (`CategoryId`),
  KEY `IX_user_admin_roles_UserId` (`UserId`),
  CONSTRAINT `FK_user_admin_roles_admin_roles_AdminRoleId` FOREIGN KEY (`AdminRoleId`) REFERENCES `admin_roles` (`Id`) ON DELETE RESTRICT,
  CONSTRAINT `FK_user_admin_roles_categories_CategoryId` FOREIGN KEY (`CategoryId`) REFERENCES `categories` (`id`) ON DELETE RESTRICT,
  CONSTRAINT `FK_user_admin_roles_users_UserId` FOREIGN KEY (`UserId`) REFERENCES `users` (`id`) ON DELETE RESTRICT
) ENGINE=InnoDB DEFAULT CHARSET=utf8mb4;

CREATE TABLE `corpu_assets` (
  `id` int NOT NULL AUTO_INCREMENT,
  `asset_code` varchar(100) NOT NULL,
  `category_id` int NULL,
  `condition` varchar(50) NOT NULL,
  `created_at` datetime(6) NOT NULL,
  `description` text NULL,
  `image` varchar(255) NULL,
  `location_id` int NULL,
  `name` varchar(255) NOT NULL,
  `status` varchar(50) NOT NULL,
  `updated_at` datetime(6) NOT NULL,
  CONSTRAINT `PK_corpu_assets` PRIMARY KEY (`id`),
  KEY `IX_corpu_assets_category_id` (`category_id`),
  KEY `IX_corpu_assets_location_id` (`location_id`),
  CONSTRAINT `FK_corpu_assets_categories_category_id` FOREIGN KEY (`category_id`) REFERENCES `categories` (`id`) ON DELETE RESTRICT,
  CONSTRAINT `FK_corpu_assets_locations_location_id` FOREIGN KEY (`location_id`) REFERENCES `locations` (`id`) ON DELETE RESTRICT
) ENGINE=InnoDB DEFAULT CHARSET=utf8mb4;

CREATE TABLE `corpu_asset_assignments` (
  `id` int NOT NULL AUTO_INCREMENT,
  `assigned_at` datetime(6) NOT NULL,
  `assigned_by_user_id` int NOT NULL,
  `corpu_asset_id` int NOT NULL,
  `custom_user_name` varchar(255) NULL,
  `expected_return_date` datetime(6) NULL,
  `final_condition` varchar(50) NULL,
  `initial_condition` varchar(50) NOT NULL,
  `notes` text NULL,
  `returned_at` datetime(6) NULL,
  `status` varchar(50) NOT NULL,
  `user_id` int NULL,
  CONSTRAINT `PK_corpu_asset_assignments` PRIMARY KEY (`id`),
  KEY `IX_corpu_asset_assignments_assigned_by_user_id` (`assigned_by_user_id`),
  KEY `IX_corpu_asset_assignments_corpu_asset_id` (`corpu_asset_id`),
  KEY `IX_corpu_asset_assignments_user_id` (`user_id`),
  CONSTRAINT `FK_corpu_asset_assignments_users_assigned_by_user_id` FOREIGN KEY (`assigned_by_user_id`) REFERENCES `users` (`id`) ON DELETE RESTRICT,
  CONSTRAINT `FK_corpu_asset_assignments_corpu_assets_corpu_asset_id` FOREIGN KEY (`corpu_asset_id`) REFERENCES `corpu_assets` (`id`) ON DELETE RESTRICT,
  CONSTRAINT `FK_corpu_asset_assignments_users_user_id` FOREIGN KEY (`user_id`) REFERENCES `users` (`id`) ON DELETE RESTRICT
) ENGINE=InnoDB DEFAULT CHARSET=utf8mb4;

CREATE TABLE `products` (
  `id` int NOT NULL AUTO_INCREMENT,
  `barcode_type` varchar(100) NULL,
  `category_id` int NULL,
  `created_at` datetime(6) NOT NULL,
  `current_stock` int NOT NULL,
  `description` text NULL,
  `image` varchar(255) NULL,
  `images` json NULL,
  `initial_stock` int NOT NULL,
  `is_hidden` int NOT NULL,
  `location_id` int NULL,
  `min_stock` int NOT NULL,
  `name` varchar(255) NOT NULL,
  `position_image` varchar(255) NULL,
  `sku` varchar(100) NOT NULL,
  `transaction_type` varchar(50) NULL,
  `unit_id` int NULL,
  `updated_at` datetime(6) NOT NULL,
  `value` int NOT NULL,
  CONSTRAINT `PK_products` PRIMARY KEY (`id`),
  KEY `IX_products_category_id` (`category_id`),
  KEY `IX_products_location_id` (`location_id`),
  KEY `IX_products_unit_id` (`unit_id`),
  CONSTRAINT `FK_products_categories_category_id` FOREIGN KEY (`category_id`) REFERENCES `categories` (`id`) ON DELETE RESTRICT,
  CONSTRAINT `FK_products_locations_location_id` FOREIGN KEY (`location_id`) REFERENCES `locations` (`id`) ON DELETE RESTRICT,
  CONSTRAINT `FK_products_units_unit_id` FOREIGN KEY (`unit_id`) REFERENCES `units` (`id`) ON DELETE RESTRICT
) ENGINE=InnoDB DEFAULT CHARSET=utf8mb4;

CREATE TABLE `product_variants` (
  `id` int NOT NULL AUTO_INCREMENT,
  `color` varchar(255) NULL,
  `created_at` datetime(6) NULL,
  `image` varchar(255) NULL,
  `is_hidden` int NOT NULL,
  `product_id` int NOT NULL,
  `size` varchar(255) NULL,
  `sku` varchar(255) NULL,
  `stock` int NOT NULL,
  `updated_at` datetime(6) NULL,
  CONSTRAINT `PK_product_variants` PRIMARY KEY (`id`),
  KEY `IX_product_variants_product_id` (`product_id`),
  CONSTRAINT `FK_product_variants_products_product_id` FOREIGN KEY (`product_id`) REFERENCES `products` (`id`) ON DELETE RESTRICT
) ENGINE=InnoDB DEFAULT CHARSET=utf8mb4;

CREATE TABLE `profile_requests` (
  `id` int NOT NULL AUTO_INCREMENT,
  `created_at` datetime(6) NULL,
  `division_id` int NULL,
  `email` varchar(255) NOT NULL,
  `name` varchar(255) NOT NULL,
  `nrp` varchar(255) NOT NULL,
  `status` varchar(50) NOT NULL,
  `updated_at` datetime(6) NULL,
  `user_id` int NOT NULL,
  CONSTRAINT `PK_profile_requests` PRIMARY KEY (`id`),
  KEY `IX_profile_requests_division_id` (`division_id`),
  KEY `IX_profile_requests_user_id` (`user_id`),
  CONSTRAINT `FK_profile_requests_divisions_division_id` FOREIGN KEY (`division_id`) REFERENCES `divisions` (`id`) ON DELETE RESTRICT,
  CONSTRAINT `FK_profile_requests_users_user_id` FOREIGN KEY (`user_id`) REFERENCES `users` (`id`) ON DELETE RESTRICT
) ENGINE=InnoDB DEFAULT CHARSET=utf8mb4;

CREATE TABLE `transactions` (
  `id` int NOT NULL AUTO_INCREMENT,
  `admin_approver_id` int NULL,
  `admin_notes` varchar(500) NULL,
  `applicant_name` varchar(255) NULL,
  `applicant_nrp` varchar(50) NULL,
  `approver_id` int NULL,
  `borrow_duration_days` int NULL,
  `borrow_start_date` date NULL,
  `created_at` datetime(6) NOT NULL,
  `division_id` int NULL,
  `documentation_link` varchar(500) NULL,
  `documentation_notes` text NULL,
  `documentation_photo` text NULL,
  `documentation_uploaded_at` datetime(6) NULL,
  `event_date` date NULL,
  `event_end_date` date NULL,
  `event_name` varchar(255) NULL,
  `expected_return_date` date NULL,
  `group_id` varchar(32) NOT NULL,
  `handover_approved_at` datetime(6) NULL,
  `handover_notes` text NULL,
  `handover_photo` text NULL,
  `handover_recipient_name` varchar(255) NULL,
  `handover_timestamp` datetime(6) NULL,
  `handover_uploaded_by` varchar(10) NULL,
  `is_return_draft` int NULL,
  `last_revision_stage` varchar(50) NULL,
  `manager_approver_id` int NULL,
  `manager_notes` varchar(500) NULL,
  `notes` varchar(500) NULL,
  `original_pickup_date` date NULL,
  `original_quantity` int NULL,
  `pending_return_quantity` int NULL,
  `pickup_date` date NULL,
  `product_id` int NOT NULL,
  `product_variant_id` int NULL,
  `quantity` int NULL,
  `rejection_reason` varchar(500) NULL,
  `request_type` varchar(50) NULL,
  `requester_id` int NOT NULL,
  `return_condition` varchar(255) NULL,
  `return_photo` varchar(255) NULL,
  `return_reason` varchar(500) NULL,
  `return_rejection_reason` varchar(500) NULL,
  `return_status` varchar(50) NULL,
  `returned_at` datetime(6) NULL,
  `returned_quantity` int NULL,
  `staff_inventory_approver_id` int NULL,
  `staff_inventory_notes` varchar(500) NULL,
  `status` varchar(50) NOT NULL,
  `type` varchar(50) NOT NULL,
  `updated_at` datetime(6) NOT NULL,
  `used_by` varchar(100) NULL,
  CONSTRAINT `PK_transactions` PRIMARY KEY (`id`),
  KEY `IX_transactions_admin_approver_id` (`admin_approver_id`),
  KEY `IX_transactions_approver_id` (`approver_id`),
  KEY `IX_transactions_division_id` (`division_id`),
  KEY `IX_transactions_group_id` (`group_id`),
  KEY `IX_transactions_manager_approver_id` (`manager_approver_id`),
  KEY `IX_transactions_product_id` (`product_id`),
  KEY `IX_transactions_product_variant_id` (`product_variant_id`),
  KEY `IX_transactions_requester_id` (`requester_id`),
  KEY `IX_transactions_staff_inventory_approver_id` (`staff_inventory_approver_id`),
  CONSTRAINT `FK_transactions_users_admin_approver_id` FOREIGN KEY (`admin_approver_id`) REFERENCES `users` (`id`) ON DELETE RESTRICT,
  CONSTRAINT `FK_transactions_users_approver_id` FOREIGN KEY (`approver_id`) REFERENCES `users` (`id`) ON DELETE RESTRICT,
  CONSTRAINT `FK_transactions_divisions_division_id` FOREIGN KEY (`division_id`) REFERENCES `divisions` (`id`) ON DELETE RESTRICT,
  CONSTRAINT `FK_transactions_users_manager_approver_id` FOREIGN KEY (`manager_approver_id`) REFERENCES `users` (`id`) ON DELETE RESTRICT,
  CONSTRAINT `FK_transactions_products_product_id` FOREIGN KEY (`product_id`) REFERENCES `products` (`id`) ON DELETE RESTRICT,
  CONSTRAINT `FK_transactions_product_variants_product_variant_id` FOREIGN KEY (`product_variant_id`) REFERENCES `product_variants` (`id`) ON DELETE RESTRICT,
  CONSTRAINT `FK_transactions_users_requester_id` FOREIGN KEY (`requester_id`) REFERENCES `users` (`id`) ON DELETE RESTRICT,
  CONSTRAINT `FK_transactions_users_staff_inventory_approver_id` FOREIGN KEY (`staff_inventory_approver_id`) REFERENCES `users` (`id`) ON DELETE RESTRICT
) ENGINE=InnoDB DEFAULT CHARSET=utf8mb4;

CREATE TABLE `stock_logs` (
  `id` int NOT NULL AUTO_INCREMENT,
  `created_at` datetime(6) NOT NULL,
  `product_id` int NOT NULL,
  `stock_after` int NOT NULL,
  `stock_before` int NOT NULL,
  `transaction_id` int NOT NULL,
  `updated_at` datetime(6) NOT NULL,
  CONSTRAINT `PK_stock_logs` PRIMARY KEY (`id`),
  KEY `IX_stock_logs_product_id` (`product_id`),
  KEY `IX_stock_logs_transaction_id` (`transaction_id`),
  CONSTRAINT `FK_stock_logs_products_product_id` FOREIGN KEY (`product_id`) REFERENCES `products` (`id`) ON DELETE RESTRICT,
  CONSTRAINT `FK_stock_logs_transactions_transaction_id` FOREIGN KEY (`transaction_id`) REFERENCES `transactions` (`id`) ON DELETE RESTRICT
) ENGINE=InnoDB DEFAULT CHARSET=utf8mb4;

CREATE TABLE `__EFMigrationsHistory` (
  `MigrationId` varchar(150) NOT NULL,
  `ProductVersion` varchar(32) NOT NULL,
  CONSTRAINT `PK___EFMigrationsHistory` PRIMARY KEY (`MigrationId`)
) ENGINE=InnoDB DEFAULT CHARSET=utf8mb4;

INSERT INTO `__EFMigrationsHistory` (`MigrationId`,`ProductVersion`) VALUES
('20260713032839_InitialCreate','9.0.0'),
('20260721022352_AddApproversPerStage','9.0.0'),
('20260729060354_AddCorpuAssetsTable','9.0.0'),
('20260729145403_AllowCustomUserInCorpuAssignment','9.0.0'),
('20260730032946_AddDataProtectionKeys','9.0.0'),
('20260805015037_AddSessionCacheTable','9.0.0'),
('20260915031612_RemoveIsReturnableFromProduct','9.0.0'),
('20261002050000_PersistTransactionGroups','9.0.0');

-- ---- data induk ----
INSERT INTO `categories` (`id`,`created_at`,`description`,`name`,`updated_at`) VALUES
(1,'2026-05-11 12:17:24',NULL,'Bahan makanan','2026-05-11 12:17:24'),
(3,'2026-05-11 13:40:10',NULL,'Perlengkapan acara','2026-05-11 13:40:10'),
(4,'2026-05-11 13:40:10',NULL,'Perlengkapan fasilitas','2026-05-11 13:40:10'),
(6,'2026-05-11 13:40:10',NULL,'Suvenir','2026-05-11 13:40:10'),
(8,'2026-05-11 13:40:11',NULL,'Alat musik','2026-06-10 02:48:54'),
(9,'2026-05-11 13:40:11',NULL,'Elektronik','2026-05-11 13:40:11'),
(10,'2026-09-14 16:00:00','Aset Perusahaan','Aset dokumentasi','2026-09-14 16:00:00');
INSERT INTO `divisions` (`id`,`created_at`,`description`,`name`,`updated_at`) VALUES
(1,'2026-05-26 09:46:46',NULL,'CCS','2026-05-26 09:46:46'),
(2,'2026-05-26 09:46:46',NULL,'CFA','2026-05-26 09:46:46'),
(3,'2026-05-26 09:46:46',NULL,'CHCU','2026-05-26 09:46:46'),
(4,'2026-05-26 09:46:46',NULL,'CRA','2026-05-26 09:46:46'),
(5,'2026-05-26 09:46:46',NULL,'CST','2026-05-26 09:46:46'),
(6,'2026-05-26 09:46:46',NULL,'DAD','2026-05-26 09:46:46'),
(7,'2026-05-26 09:46:46',NULL,'GLG','2026-05-26 09:46:46'),
(8,'2026-05-26 09:46:46',NULL,'MKT','2026-05-26 09:46:46'),
(9,'2026-05-26 09:46:46',NULL,'PIN','2026-05-26 09:46:46'),
(10,'2026-05-26 09:46:46',NULL,'PRT','2026-05-26 09:46:46'),
(11,'2026-05-26 09:46:46',NULL,'SOD','2026-05-26 09:46:46'),
(12,'2026-05-26 09:46:46',NULL,'SVC','2026-05-26 09:46:46'),
(13,'2026-05-26 09:46:46',NULL,'TMO','2026-05-26 09:46:46'),
(14,'2026-05-26 09:46:46',NULL,'TSO','2026-05-26 09:46:46');
INSERT INTO `locations` (`id`,`created_at`,`description`,`name`,`updated_at`) VALUES
(1,'2026-05-11 12:57:18','Gudang lt 1','Gudang','2026-05-11 12:57:18'),
(2,'2026-05-11 13:40:10',NULL,'Storage Room','2026-05-11 13:40:10'),
(4,'2026-05-11 13:40:10',NULL,'Makeup Room','2026-05-11 13:40:10'),
(12,'2026-09-14 16:00:00','Gudang studio','Gudang studio','2026-09-14 16:00:00'),
(13,'2026-09-14 16:00:00','Loker infra','Loker infra','2026-09-14 16:00:00');
INSERT INTO `units` (`id`,`created_at`,`name`,`updated_at`) VALUES
(1,'2026-05-26 09:46:41','Mix (4 Bungkus Kecil, 1 Pack Besar, 3 Roll Bekas)','2026-05-26 09:46:41'),
(2,'2026-05-26 09:46:41','Pack Jaring','2026-05-26 09:46:41'),
(3,'2026-05-26 09:46:41','Pcs','2026-05-26 09:46:41'),
(4,'2026-05-26 09:46:41','2M X 1M','2026-05-26 09:46:41'),
(5,'2026-05-26 09:46:41','Pasang','2026-05-26 09:46:41'),
(6,'2026-05-26 09:46:41','Bungkus','2026-05-26 09:46:41'),
(7,'2026-05-26 09:46:41','Pack','2026-05-26 09:46:41'),
(8,'2026-05-26 09:46:41','Sachet','2026-05-26 09:46:41'),
(9,'2026-05-26 09:46:41','Sachet Kecil','2026-05-26 09:46:41'),
(10,'2026-05-26 09:46:41','Box','2026-05-26 09:46:41'),
(11,'2026-05-26 09:46:41','Lembar','2026-05-26 09:46:41'),
(12,'2026-05-26 09:46:41','Buah','2026-05-26 09:46:41'),
(13,'2026-05-26 09:46:42','Toples','2026-05-26 09:46:42'),
(14,'2026-05-26 09:46:42','Set','2026-05-26 09:46:42'),
(15,'2026-05-26 09:46:42','7 Pack (Warna-warni), 1 Pack Besar (Biru), 14 Roll','2026-05-26 09:46:42'),
(16,'2026-05-26 09:46:42','Bundle','2026-05-26 09:46:42'),
(17,'2026-05-26 09:46:42','Map','2026-05-26 09:46:42'),
(18,'2026-05-26 09:46:42','Ikat','2026-05-26 09:46:42'),
(19,'2026-05-26 09:46:42','Plastik','2026-05-26 09:46:42'),
(20,'2026-05-26 09:46:42','Unit','2026-05-26 09:46:42'),
(21,'2026-05-26 09:46:43','Board','2026-05-26 09:46:43'),
(22,'2026-05-26 09:46:43','Roll','2026-05-26 09:46:43'),
(23,'2026-05-26 09:46:43','Pax','2026-05-26 09:46:43'),
(24,'2026-05-26 09:46:43','Parts','2026-05-26 09:46:43'),
(25,'2026-05-26 09:46:43','Blok','2026-05-26 09:46:43'),
(26,'2026-05-26 09:46:43','Stel','2026-05-26 09:46:43'),
(27,'2026-05-26 09:46:43','Kaleng','2026-05-26 09:46:43'),
(28,'2026-05-26 09:46:43','5','2026-05-26 09:46:43'),
(29,'2026-05-26 09:46:43','Buku','2026-05-26 09:46:43'),
(30,'2026-05-26 09:46:44','Kantong','2026-05-26 09:46:44'),
(31,'2026-05-26 09:46:46','kg','2026-05-26 09:46:46'),
(32,'2026-05-26 09:46:46','liter','2026-05-26 09:46:46'),
(33,'2026-05-26 09:46:46','meter','2026-05-26 09:46:46'),
(34,'2026-06-10 04:22:10','test','2026-06-10 04:22:10'),
(35,'2026-09-14 16:00:00','Karung','2026-09-14 16:00:00');

-- ---- peran dan akun (kata sandi: password) ----
INSERT INTO `admin_roles` (`Id`,`CreatedAt`,`CreatedBy`,`Description`,`IsActive`,`Permissions`,`RoleName`,`UpdatedAt`,`UpdatedBy`) VALUES
('063e920c-626c-4fa8-a8b9-35900bb7b7b7','2026-06-09 03:57:53','System','Default role for Staff Inventoris',1,'["dashboard.view","tracking.view","approval.stage1","approval.handover","products.manage"]','staff inventoris','2026-06-10 02:37:39','System'),
('0aa48329-85e7-480d-9e62-21cd0dec8e86','2026-06-10 02:37:39','System','Default role for Super Admin',1,'["request.create","tracking.view","approval.stage1","approval.stage2","approval.manager","approval.handover","approval.return","dashboard.view","products.manage","masterdata.manage","reports.view","scanner.use","users.manage","roles.manage","approval.handover_final"]','super admin','2026-07-06 06:46:49','Super Administrator'),
('6969448e-153b-43fc-8be0-1dda5927a8a1','2026-06-09 03:57:53','System','Default role for Team Leader Infrastructure',1,'["dashboard.view","tracking.view","approval.stage2","approval.return","products.manage","masterdata.manage","approval.handover_final"]','team leader infrastructure','2026-07-06 06:46:49','System'),
('d941584b-880a-4d31-aa4c-ca04a29a43d4','2026-06-09 03:57:53','System','Default role for Manager',1,'["dashboard.view","tracking.view","approval.manager","reports.view"]','manager','2026-06-10 02:37:39','System'),
('e6ad3624-7c19-48cb-a746-b0f58f13ad31','2026-06-10 02:37:39','System','Default role for User',1,'["dashboard.view","request.create","tracking.view"]','user','2026-06-10 02:46:42','Super Administrator'),
('ec5f41d3-cec6-4d33-a220-81a18c9e1cfd','2026-06-09 03:57:53','System','Default role for PIC Studio',1,'["dashboard.view","tracking.view","approval.stage2","approval.return","products.manage","masterdata.manage","approval.handover_final"]','pic studio','2026-07-06 06:46:49','System');
INSERT INTO `users` (`id`,`created_at`,`division_id`,`email`,`email_verified_at`,`name`,`nrp`,`password`,`poin`,`remember_token`,`role`,`updated_at`) VALUES
(1,'2026-05-11 11:30:04',3,'admin@wms.com','2026-05-11 11:30:04','Della (Admin)','73216958','$2a$11$VkjVePxCtCF22TP3P9d0NuBa2wrC8pNfCuR/74lpc/DYFGUQZuYTu',1000,'tupohEJ7W6UHk61RcHxSCWsrMtF71Ut35MCUqFMMNMf3zv6Ykmtieo1jPEV6','team leader infrastructure','2026-05-26 09:46:53'),
(2,'2026-05-11 11:30:04',3,'manager@wms.com','2026-05-11 11:30:04','Anwari (Manager)','44920801','$2a$11$9i9aKpDM0euVSLSDaPdZB.Lt9pfEbrNDzBu7ttl7aIzH5zojCZZGK',1000,'qxl2W9eeqk','manager','2026-05-26 09:46:53'),
(3,'2026-05-26 09:46:53',3,'superadmin@wms.com',NULL,'Super Administrator','35610885','$2a$11$Hx1aOms8HlrdnqZzE1UxXOg5sySQ.l0NdZW.kyElfjWRWcT7Lxc3S',400,NULL,'Super Admin','2026-05-26 09:46:53'),
(4,'2026-06-10 03:03:39',2,'user@wms.com',NULL,'User','1340120938','$2a$11$MVRgXlgTvo.A3C49f4N/HO9sAdQjOsIlHCEmruTrKUCN3n6xzv1mq',1000,NULL,'user','2026-06-10 03:03:39'),
(5,'2026-07-06 06:46:48',3,'si@wms.com',NULL,'Ceri (Staff Inventoris)','46990117','$2a$11$.hXO9dH80ySQmJhqlj4oW.EBof2NQceDQruvFcFSPESZxo5ZI8c4S',1000,NULL,'staff inventoris','2026-07-06 06:46:48'),
(6,'2026-07-06 06:46:48',3,'pic@wms.com',NULL,'Taruna (PIC Studio)','75302264','$2a$11$3jpKDw/VKuZMN8yGKh6UE.EMx9FH05aaY/xSJyNsVCV5p3FOAUinO',1000,NULL,'pic studio','2026-07-06 06:46:48');
INSERT INTO `user_admin_roles` (`Id`,`AdminRoleId`,`CategoryId`,`CreatedAt`,`CreatedBy`,`UserId`) VALUES
('29ed9394-6624-434b-bb04-6bd293cb4ebb','6969448e-153b-43fc-8be0-1dda5927a8a1',6,'2026-07-06 08:44:56','System',1),
('29ed9394-6624-434b-bb04-6bd293cb4ebd','6969448e-153b-43fc-8be0-1dda5927a8a1',4,'2026-07-06 08:44:56','System',1),
('29ed9394-6624-434b-bb04-6bd293cb4ebf','6969448e-153b-43fc-8be0-1dda5927a8a1',3,'2026-07-06 08:44:56','System',1),
('1bef87d2-62c3-4d48-a142-837b59ad5f79','d941584b-880a-4d31-aa4c-ca04a29a43d4',NULL,'2026-07-06 08:44:56','System',2),
('6134fa61-54c8-4d16-8964-0b6ed05badbd','0aa48329-85e7-480d-9e62-21cd0dec8e86',NULL,'2026-06-10 02:42:39','Super Administrator',3),
('1b761eb3-6a38-49ab-820b-c8a691c36c96','e6ad3624-7c19-48cb-a746-b0f58f13ad31',NULL,'2026-07-06 08:44:56','System',4),
('80404596-aaa1-439f-b1ff-d92042fcec80','063e920c-626c-4fa8-a8b9-35900bb7b7b7',NULL,'2026-07-06 08:44:56','System',5),
('93cfde80-3b73-4c1f-a07f-31bea249515e','ec5f41d3-cec6-4d33-a220-81a18c9e1cfd',9,'2026-07-06 08:44:56','System',6),
('93cfde80-3b73-4c1f-a07f-31bea249515f','ec5f41d3-cec6-4d33-a220-81a18c9e1cfd',4,'2026-07-06 08:44:56','System',6),
('93cfde80-3b73-4c1f-a07f-31bea2495160','ec5f41d3-cec6-4d33-a220-81a18c9e1cfd',8,'2026-07-06 08:44:56','System',6);

-- ---- barang ----
INSERT INTO `products` (`id`,`barcode_type`,`category_id`,`created_at`,`current_stock`,`description`,`image`,`images`,`initial_stock`,`is_hidden`,`location_id`,`min_stock`,`name`,`position_image`,`sku`,`transaction_type`,`unit_id`,`updated_at`,`value`) VALUES
(1,'TYPE_CODE_128',3,'2026-05-11 13:46:23.000000',18,NULL,'images/products/97af8e4c-7d24-4a79-8359-fbfee5781bbc.jpg','["images/products/97af8e4c-7d24-4a79-8359-fbfee5781bbc.jpg"]',8,0,1,0,'Stick Ice Cream',NULL,'GME-260511-0001','BORROW',1,'2026-09-15 08:00:00.000000',0),
(2,'TYPE_CODE_128',3,'2026-05-11 13:46:23.000000',127,NULL,'/images/products/YFSOpvscJWF42hEyefx3qENxb8tM9DwDByqjx2gU.jpg','["/images/products/YFSOpvscJWF42hEyefx3qENxb8tM9DwDByqjx2gU.jpg"]',1,0,1,0,'Bola kecil',NULL,'GME-260511-0002','BORROW',2,'2026-09-15 08:00:00.000000',0),
(3,'TYPE_CODE_128',3,'2026-05-11 13:46:23.000000',6,NULL,'/images/products/1CQOEPfy6r9zrGCCfMR22bzSI6uBeQbCZKryYqWc.jpg','["/images/products/1CQOEPfy6r9zrGCCfMR22bzSI6uBeQbCZKryYqWc.jpg"]',6,0,1,0,'Caping',NULL,'GME-260511-0003','BORROW',3,'2026-09-15 08:00:00.000000',0),
(4,'TYPE_CODE_128',3,'2026-05-11 13:46:23.000000',6,NULL,'images/products/416d7a73-1f37-4670-a291-41fa5faff681.jpg','["images/products/416d7a73-1f37-4670-a291-41fa5faff681.jpg"]',6,0,1,0,'Pompa Balon',NULL,'GME-260511-0004','BORROW',3,'2026-09-15 08:00:00.000000',0),
(5,'TYPE_CODE_128',3,'2026-05-11 13:46:23.000000',12,NULL,'/images/products/RSanEEGxn7ucC5TiFyBRGTirmVjgHlCBxAx6zkjM.jpg','["/images/products/RSanEEGxn7ucC5TiFyBRGTirmVjgHlCBxAx6zkjM.jpg"]',12,0,1,0,'Keranjang Sampah',NULL,'GME-260511-0005','BORROW',3,'2026-09-15 08:00:00.000000',0),
(6,'TYPE_CODE_128',4,'2026-05-11 13:46:23.000000',1,NULL,'images/products/1dd3acf0-c756-40d1-82f6-c82b56884652.jpg','["images/products/1dd3acf0-c756-40d1-82f6-c82b56884652.jpg"]',1,0,1,0,'Kain Hitam',NULL,'FCY-260511-0001','REQUEST',3,'2026-09-15 08:00:00.000000',50),
(7,'TYPE_CODE_128',3,'2026-05-11 13:46:23.000000',343,NULL,'/images/products/v4u7gSNCAueE1hczAsWFQ90tdJMq1cH9CcwcWzXF.jpg','["/images/products/v4u7gSNCAueE1hczAsWFQ90tdJMq1cH9CcwcWzXF.jpg"]',343,0,1,0,'Sumpit',NULL,'GME-260511-0006','BORROW',5,'2026-09-15 08:00:00.000000',0),
(8,'TYPE_CODE_128',3,'2026-05-11 13:46:23.000000',42,NULL,'/images/products/I46Pb7zcrKaf6sxggvhKPY9iaOXP3EVbMnlJpSuw.jpg','["/images/products/I46Pb7zcrKaf6sxggvhKPY9iaOXP3EVbMnlJpSuw.jpg"]',42,0,1,0,'Bola Tenis',NULL,'GME-260511-0007','BORROW',3,'2026-09-15 08:00:00.000000',0),
(9,'TYPE_CODE_128',3,'2026-05-11 13:46:23.000000',49,NULL,'/images/products/OYINvaOUZVzJO6Qif8XhPQuqenY83juAsGdmQKSR.jpg','["/images/products/OYINvaOUZVzJO6Qif8XhPQuqenY83juAsGdmQKSR.jpg"]',49,0,1,0,'Bola Pingpong',NULL,'GME-260511-0008','BORROW',3,'2026-09-15 08:00:00.000000',0),
(10,'TYPE_CODE_128',3,'2026-05-11 13:46:23.000000',12,NULL,NULL,NULL,12,1,1,0,'Bola Golf',NULL,'GME-260511-0009','BORROW',3,'2026-09-15 14:38:12.756452',0),
(11,'TYPE_CODE_128',3,'2026-05-11 13:46:23.000000',45,NULL,NULL,NULL,45,1,1,0,'Bola Kelereng',NULL,'GME-260511-0010','BORROW',3,'2026-09-15 14:38:11.085896',0),
(12,'TYPE_CODE_128',1,'2026-05-11 13:46:23.000000',6,NULL,'/images/products/fe1be027-140b-46f2-938b-3f9ddcbaab31.png','["/images/products/fe1be027-140b-46f2-938b-3f9ddcbaab31.png"]',6,0,2,0,'Tepung Maizena exp Nov 2026',NULL,'MKN-260511-0001','REQUEST',3,'2026-09-15 08:00:00.000000',50),
(13,'TYPE_CODE_128',1,'2026-05-11 13:46:23.000000',6,NULL,'/images/products/6b7c71c3-7f64-47c9-81fc-76504f42ffa6.png','["/images/products/6b7c71c3-7f64-47c9-81fc-76504f42ffa6.png"]',6,0,2,0,'Tepung Roti exp 27 Nov 2026',NULL,'MKN-260511-0002','REQUEST',3,'2026-09-15 08:00:00.000000',50),
(14,'TYPE_CODE_128',1,'2026-05-11 13:46:23.000000',10,NULL,'/images/products/930e7a72-53c6-4e3f-83e4-2519085201ad.png','["/images/products/930e7a72-53c6-4e3f-83e4-2519085201ad.png"]',10,0,2,0,'Santan exp April 2027',NULL,'MKN-260511-0003','REQUEST',3,'2026-09-15 08:00:00.000000',50),
(15,'TYPE_CODE_128',4,'2026-05-11 13:46:23.000000',5,NULL,'/images/products/4b916ea2-06c8-4526-912c-9ddedc46460d.png','["/images/products/4b916ea2-06c8-4526-912c-9ddedc46460d.png"]',5,0,2,0,'Tissue',NULL,'FCY-260511-0003','REQUEST',3,'2026-09-15 08:00:00.000000',50),
(16,'TYPE_CODE_128',1,'2026-05-11 13:46:23.000000',5,NULL,'/images/products/df3340e3-d01b-4777-979a-4a1c61983d07.png','["/images/products/df3340e3-d01b-4777-979a-4a1c61983d07.png"]',5,0,2,0,'Gula exp 2027',NULL,'MKN-260511-0004','REQUEST',3,'2026-09-15 08:00:00.000000',50),
(17,'TYPE_CODE_128',1,'2026-05-11 13:46:23.000000',1,NULL,'/images/products/77fcb040-6ce8-4c50-92dd-e96870fde9d8.png','["/images/products/77fcb040-6ce8-4c50-92dd-e96870fde9d8.png"]',1,0,2,0,'Gula halus rose brand exp nov 27',NULL,'MKN-260511-0005','REQUEST',3,'2026-09-15 08:00:00.000000',50),
(18,'TYPE_CODE_128',1,'2026-05-11 13:46:23.000000',6,NULL,'/images/products/82bcff1c-2bb3-4322-927e-cb9ad6c5f234.png','["/images/products/82bcff1c-2bb3-4322-927e-cb9ad6c5f234.png"]',6,0,2,0,'Blue Band',NULL,'MKN-260511-0006','REQUEST',3,'2026-09-15 08:00:00.000000',50),
(19,'TYPE_CODE_128',1,'2026-05-11 13:46:23.000000',8,NULL,NULL,NULL,8,1,2,0,'Dancow exp Maret 2027',NULL,'MKN-260511-0007','REQUEST',3,'2026-09-15 14:37:45.054076',50),
(20,'TYPE_CODE_128',1,'2026-05-11 13:46:23.000000',18,NULL,'/images/products/6c1c9b27-9735-46d3-95b6-f9e7d8081d72.png','["/images/products/6c1c9b27-9735-46d3-95b6-f9e7d8081d72.png"]',18,0,2,0,'Frisian flag Exp Agustus 2026',NULL,'MKN-260511-0008','REQUEST',3,'2026-09-15 08:00:00.000000',50),
(21,'TYPE_CODE_128',1,'2026-05-11 13:46:23.000000',15,'','/images/products/36b1998e-d477-414a-93ae-1030d72e3043.png','["/images/products/36b1998e-d477-414a-93ae-1030d72e3043.png"]',15,0,2,0,'Ladaku Exp 2029',NULL,'MKN-260511-0009','REQUEST',3,'2026-09-15 14:38:01.282210',50),
(22,'TYPE_CODE_128',1,'2026-05-11 13:46:23.000000',2,NULL,'/images/products/44368330-3f22-4f9a-963d-c5b6545a4bdf.png','["/images/products/44368330-3f22-4f9a-963d-c5b6545a4bdf.png"]',2,0,2,0,'Fermipan Exp 2027',NULL,'MKN-260511-0010','REQUEST',3,'2026-09-15 08:00:00.000000',50),
(23,'TYPE_CODE_128',3,'2026-05-11 13:46:23.000000',1,NULL,'/images/products/DeOEcX3iAyaQXZ6GcoyTDhaggRpWemmck6yI0fyd.jpg','["/images/products/DeOEcX3iAyaQXZ6GcoyTDhaggRpWemmck6yI0fyd.jpg"]',1,0,1,0,'Ember Merah',NULL,'GME-260511-0011','BORROW',3,'2026-09-15 08:00:00.000000',0),
(24,'TYPE_CODE_128',3,'2026-05-11 13:46:23.000000',48,NULL,NULL,NULL,48,1,1,0,'Mission Impossible (Permainan Bambu Biru Merah)',NULL,'GME-260511-0012','BORROW',3,'2026-09-15 14:38:16.506123',0),
(25,'TYPE_CODE_128',3,'2026-05-11 13:46:23.000000',1,NULL,'/images/products/VMaADTsap8BDLFkiq3rt7zs96Xt30DirwaCTdTcJ.jpg','["/images/products/VMaADTsap8BDLFkiq3rt7zs96Xt30DirwaCTdTcJ.jpg"]',1,0,1,0,'The Master of Risk',NULL,'GME-260511-0013','BORROW',3,'2026-09-15 08:00:00.000000',0),
(26,'TYPE_CODE_128',3,'2026-05-11 13:46:23.000000',60,NULL,'/images/products/mJz9HRN3g518TBtMh0GMpbRInuoHbSv3Edxr6TAz.jpg','["/images/products/mJz9HRN3g518TBtMh0GMpbRInuoHbSv3Edxr6TAz.jpg"]',60,0,1,0,'Spot The Difference',NULL,'GME-260511-0014','BORROW',3,'2026-09-15 08:00:00.000000',0),
(27,'TYPE_CODE_128',3,'2026-05-11 13:46:23.000000',32,NULL,'images/products/cc4f6869-d783-4cc9-ad0a-d7a053050dda.jpg','["images/products/cc4f6869-d783-4cc9-ad0a-d7a053050dda.jpg"]',32,0,1,0,'Puzzle taplak',NULL,'GME-260511-0015','BORROW',3,'2026-09-15 08:00:00.000000',0),
(28,'TYPE_CODE_128',3,'2026-05-11 13:46:23.000000',3,NULL,'/images/products/30879695-01c0-4d5a-bfa5-d9683d6384fc.png','["/images/products/30879695-01c0-4d5a-bfa5-d9683d6384fc.png"]',1,0,2,0,'Cash drawer',NULL,'GME-260511-0016','BORROW',3,'2026-09-15 08:00:00.000000',0),
(29,'TYPE_CODE_128',3,'2026-05-11 13:46:23.000000',1,NULL,'/images/products/KqoOmKGaMsQEVdKoFb2jyPi8NtUU3YJp8PyHZNfd.jpg','["/images/products/KqoOmKGaMsQEVdKoFb2jyPi8NtUU3YJp8PyHZNfd.jpg", "/images/products/P7FcFBkJEehWvJP6DrtvXDw7bH7xxqz2Y0Ss2Cn6.jpg"]',1,0,1,0,'Labble Scrabble (Board Only)',NULL,'GME-260511-0017','BORROW',3,'2026-09-15 08:00:00.000000',0),
(30,'TYPE_CODE_128',3,'2026-05-11 13:46:23.000000',13,NULL,'/images/products/Ph9VYHzVGJQGy0lQe5vXGTYm5Bc2IY5Su9nmXi8i.jpg','["/images/products/Ph9VYHzVGJQGy0lQe5vXGTYm5Bc2IY5Su9nmXi8i.jpg"]',13,0,1,0,'Lego besar Hijau',NULL,'GME-260511-0018','BORROW',3,'2026-09-15 08:00:00.000000',0),
(31,'TYPE_CODE_128',3,'2026-05-11 13:46:23.000000',1,NULL,'/images/products/9NRUks55CKuWbu7bM9VcirvmlM5RHNq0hJYg3lYd.jpg','["/images/products/9NRUks55CKuWbu7bM9VcirvmlM5RHNq0hJYg3lYd.jpg"]',1,0,1,0,'Lego kecil',NULL,'GME-260511-0019','BORROW',3,'2026-09-15 08:00:00.000000',0),
(32,'TYPE_CODE_128',1,'2026-05-11 13:46:23.000000',6,NULL,'/images/products/6cf2a55a-a34d-4992-8eda-da0cc2744cae.png','["/images/products/6cf2a55a-a34d-4992-8eda-da0cc2744cae.png"]',6,0,2,0,'Minyak exp des 27',NULL,'MKN-260511-0012','REQUEST',3,'2026-09-15 08:00:00.000000',50),
(33,'TYPE_CODE_128',1,'2026-05-11 13:46:23.000000',2,NULL,'/images/products/f72f42e6-5094-4bd9-bf69-cf3a84a5406f.png','["/images/products/f72f42e6-5094-4bd9-bf69-cf3a84a5406f.png"]',2,0,2,0,'Tepung Terigu exp mei 27',NULL,'MKN-260511-0013','REQUEST',3,'2026-09-15 08:00:00.000000',50),
(34,'TYPE_CODE_128',1,'2026-05-11 13:46:23.000000',3,NULL,'/images/products/485606bf-554e-49d2-aef9-2e280effc972.png','["/images/products/485606bf-554e-49d2-aef9-2e280effc972.png"]',3,0,2,0,'Tepung terigu',NULL,'MKN-260511-0014','REQUEST',3,'2026-09-15 08:00:00.000000',50),
(35,'TYPE_CODE_128',1,'2026-05-11 13:46:23.000000',2,NULL,'/images/products/7bd1adef-0402-48a1-a4f7-29007f690f58.png','["/images/products/7bd1adef-0402-48a1-a4f7-29007f690f58.png"]',2,0,2,0,'Tepung Tapioka exp des 27',NULL,'MKN-260511-0015','REQUEST',3,'2026-09-15 08:00:00.000000',50),
(36,'TYPE_CODE_128',3,'2026-05-11 13:46:23.000000',1,NULL,'/images/products/dKyXIzIEVGatN0CR7pOQ9FDGV67z5QEnN1yXTjzb.jpg','["/images/products/dKyXIzIEVGatN0CR7pOQ9FDGV67z5QEnN1yXTjzb.jpg"]',1,0,1,0,'Lost in Paris',NULL,'GME-260511-0020','BORROW',3,'2026-09-15 08:00:00.000000',0),
(37,'TYPE_CODE_128',3,'2026-05-11 13:46:23.000000',1,NULL,'images/products/86564e04-428a-4234-b300-d8ffe0f2317c.jpg','["images/products/86564e04-428a-4234-b300-d8ffe0f2317c.jpg"]',1,0,1,0,'Tusuk sate',NULL,'GME-260511-0021','BORROW',3,'2026-09-15 08:00:00.000000',0),
(38,'TYPE_CODE_128',3,'2026-05-11 13:46:23.000000',23,NULL,'images/products/93940702-d699-4d45-8197-b56bd4e70fd4.jpg','["images/products/93940702-d699-4d45-8197-b56bd4e70fd4.jpg"]',23,0,1,0,'Kuas',NULL,'GME-260511-0022','BORROW',3,'2026-09-15 08:00:00.000000',0),
(39,'TYPE_CODE_128',3,'2026-05-11 13:46:23.000000',4,NULL,'images/products/6273b228-35ae-4e45-b79c-9af2e7eb10f2.jpg','["images/products/6273b228-35ae-4e45-b79c-9af2e7eb10f2.jpg"]',4,0,1,0,'Set kuas',NULL,'GME-260511-0023','BORROW',3,'2026-09-15 08:00:00.000000',0),
(40,'TYPE_CODE_128',3,'2026-05-11 13:46:23.000000',3,NULL,'/images/products/rov1rStN5CVYIyLvilFDUJuNzU3BTuTUkPHrBFfC.jpg','["/images/products/rov1rStN5CVYIyLvilFDUJuNzU3BTuTUkPHrBFfC.jpg", "/images/products/H2KmMHGFz3dQ79KQtonWAbUYorNANgjejeVDF072.jpg"]',1,0,1,0,'Chess Set Game',NULL,'GME-260511-0024','BORROW',3,'2026-09-15 08:00:00.000000',0),
(41,'TYPE_CODE_128',3,'2026-05-11 13:46:23.000000',5,NULL,'images/products/7f81bd75-ef9e-42a3-b4db-0da832fae0f2.jpg','["images/products/7f81bd75-ef9e-42a3-b4db-0da832fae0f2.jpg"]',5,0,1,0,'Monopoli',NULL,'GME-260511-0025','BORROW',3,'2026-09-15 08:00:00.000000',0),
(42,'TYPE_CODE_128',4,'2026-05-11 13:46:23.000000',9,NULL,'images/products/f99d3dc9-e56a-4c7a-b5df-4da5ec4febf6.jpg','["images/products/f99d3dc9-e56a-4c7a-b5df-4da5ec4febf6.jpg"]',9,0,1,0,'Tali tambang plastik',NULL,'FCY-260511-0004','REQUEST',3,'2026-09-15 08:00:00.000000',50),
(43,'TYPE_CODE_128',3,'2026-05-11 13:46:23.000000',25,NULL,NULL,NULL,25,1,1,0,'Games Matras Nomor',NULL,'GME-260511-0026','BORROW',3,'2026-09-15 14:38:20.597237',0),
(44,'TYPE_CODE_128',4,'2026-05-11 13:46:23.000000',3,NULL,'/images/products/a99f60ca-5db8-41fd-b828-909402f4fa5c.png','["/images/products/a99f60ca-5db8-41fd-b828-909402f4fa5c.png"]',3,0,2,0,'Tali rapia',NULL,'FCY-260511-0005','REQUEST',3,'2026-09-15 08:00:00.000000',50),
(45,'TYPE_CODE_128',4,'2026-05-11 13:46:23.000000',8,NULL,'images/products/5e548021-b3dc-4c2c-8f63-ae518a02d857.jpg','["images/products/5e548021-b3dc-4c2c-8f63-ae518a02d857.jpg"]',8,0,1,0,'Jas ujan',NULL,'FCY-260511-0006','REQUEST',3,'2026-09-15 08:00:00.000000',50),
(46,'TYPE_CODE_128',3,'2026-05-11 13:46:23.000000',22,NULL,'images/products/88ae0e1d-7225-4448-9b85-0309bad950ce.jpg','["images/products/88ae0e1d-7225-4448-9b85-0309bad950ce.jpg"]',22,0,1,0,'Sedotan warna warni',NULL,'GME-260511-0027','BORROW',15,'2026-09-15 08:00:00.000000',0),
(47,'TYPE_CODE_128',3,'2026-05-11 13:46:23.000000',45,NULL,'images/products/235368be-3f89-43a9-9326-08e9679488d2.png','["images/products/235368be-3f89-43a9-9326-08e9679488d2.png"]',41,0,1,0,'Bel warna warni',NULL,'GME-260511-0028','BORROW',3,'2026-09-15 08:00:00.000000',0),
(48,'TYPE_CODE_128',4,'2026-05-11 13:46:23.000000',12,NULL,'/images/products/34JWNSADVpxAkZED6eCtCh3MkVgej2vrDt0VrBs6.jpg','["/images/products/34JWNSADVpxAkZED6eCtCh3MkVgej2vrDt0VrBs6.jpg"]',12,0,2,0,'Hanger',NULL,'FCY-260511-0007','REQUEST',3,'2026-09-15 08:00:00.000000',50),
(49,'TYPE_CODE_128',3,'2026-05-11 13:46:23.000000',10,NULL,'/images/products/85782708-263a-4dc0-892e-51bac6ed5f19.png','["/images/products/85782708-263a-4dc0-892e-51bac6ed5f19.png"]',6,0,1,0,'Balon Supporter',NULL,'GME-260511-0029','BORROW',3,'2026-09-15 08:00:00.000000',0),
(50,'TYPE_CODE_128',3,'2026-05-11 13:46:23.000000',1,NULL,'images/products/9f77b090-0b5c-4c3c-bb9c-c2cdf3d02117.jpg','["images/products/9f77b090-0b5c-4c3c-bb9c-c2cdf3d02117.jpg"]',1,0,1,0,'Karung',NULL,'GME-260511-0030','BORROW',3,'2026-09-15 08:00:00.000000',0);
INSERT INTO `products` (`id`,`barcode_type`,`category_id`,`created_at`,`current_stock`,`description`,`image`,`images`,`initial_stock`,`is_hidden`,`location_id`,`min_stock`,`name`,`position_image`,`sku`,`transaction_type`,`unit_id`,`updated_at`,`value`) VALUES
(51,'TYPE_CODE_128',6,'2026-05-11 13:46:23.000000',7,NULL,'/images/products/076002ca-0b80-443c-bebc-4d49fbc0c5a7.png','["/images/products/076002ca-0b80-443c-bebc-4d49fbc0c5a7.png"]',7,0,2,0,'Tumblr corpu',NULL,'MHE-260511-0001','REQUEST',3,'2026-09-15 08:00:00.000000',50),
(52,'TYPE_CODE_128',6,'2026-05-11 13:46:23.000000',5,NULL,'/images/products/0e4ea1e1-6b40-418c-a1a4-f0246cd67927.png','["/images/products/0e4ea1e1-6b40-418c-a1a4-f0246cd67927.png"]',5,0,2,0,'Tumblr IF',NULL,'MHE-260511-0002','REQUEST',3,'2026-09-15 08:00:00.000000',50),
(53,'TYPE_CODE_128',3,'2026-05-11 13:46:23.000000',1,NULL,'/images/products/sq0oAPx9GWcK7CmWgpJMYJJdUA4SGAnLsgVYoiL7.jpg','["/images/products/sq0oAPx9GWcK7CmWgpJMYJJdUA4SGAnLsgVYoiL7.jpg"]',1,0,1,0,'Dangerous Crossing',NULL,'GME-260511-0031','BORROW',3,'2026-09-15 08:00:00.000000',0),
(54,'TYPE_CODE_128',3,'2026-05-11 13:46:23.000000',2,NULL,'images/products/2d66993a-f836-4cbf-94f7-4d16ef467d08.jpg','["images/products/2d66993a-f836-4cbf-94f7-4d16ef467d08.jpg"]',2,0,1,0,'Trompet',NULL,'GME-260511-0032','BORROW',3,'2026-09-15 08:00:00.000000',0),
(55,'TYPE_CODE_128',4,'2026-05-11 13:46:23.000000',24,NULL,'images/products/d7d0afd6-4028-41ed-b71f-3a33be0acc95.jpg','["images/products/d7d0afd6-4028-41ed-b71f-3a33be0acc95.jpg"]',24,0,1,0,'Sarung Tangan',NULL,'FCY-260511-0009','REQUEST',3,'2026-09-15 08:00:00.000000',50),
(56,'TYPE_CODE_128',3,'2026-05-11 13:46:23.000000',16,NULL,'images/products/d58de4c1-8b23-4cc0-a6de-a5ba5146d9cd.jpg','["images/products/d58de4c1-8b23-4cc0-a6de-a5ba5146d9cd.jpg"]',16,0,1,0,'Matras Puzzle Angry Bird',NULL,'GME-260511-0033','BORROW',3,'2026-09-15 08:00:00.000000',0),
(57,'TYPE_CODE_128',3,'2026-05-11 13:46:23.000000',21,NULL,'images/products/34117537-c7ce-4265-813c-9e38e7cf1113.jpg','["images/products/34117537-c7ce-4265-813c-9e38e7cf1113.jpg"]',21,0,1,0,'Matras Puzzle Huruf',NULL,'GME-260511-0034','BORROW',3,'2026-09-15 08:00:00.000000',0),
(59,'TYPE_CODE_128',6,'2026-05-11 13:46:23.000000',4,NULL,NULL,NULL,4,1,4,0,'Cap Coklat',NULL,'MHE-260511-0005','REQUEST',3,'2026-09-15 14:29:29.520566',50),
(60,'TYPE_CODE_128',8,'2026-05-11 13:46:23.000000',13,NULL,'/images/products/MWqEgmHj0SIsEYzmpGwTCQwvZx0DmPZgpULgFihO.jpg','["/images/products/MWqEgmHj0SIsEYzmpGwTCQwvZx0DmPZgpULgFihO.jpg"]',5,0,1,0,'Angklung',NULL,'MSK-260511-0001','BORROW',3,'2026-09-15 08:00:00.000000',0),
(61,'TYPE_CODE_128',4,'2026-05-11 13:46:23.000000',1,NULL,'/images/products/1e47ff2a-4831-4116-8ed1-960b4fe88402.png','["/images/products/1e47ff2a-4831-4116-8ed1-960b4fe88402.png"]',1,0,1,0,'Piagam Generasi Muda 2015',NULL,'FCY-260511-0010','REQUEST',3,'2026-09-15 08:00:00.000000',50),
(62,'TYPE_CODE_128',4,'2026-05-11 13:46:23.000000',1,NULL,'/images/products/7e4ce4db-a96b-4e0d-88f7-887070e7f294.png','["/images/products/7e4ce4db-a96b-4e0d-88f7-887070e7f294.png"]',1,0,1,0,'Photo Frame',NULL,'FCY-260511-0011','REQUEST',3,'2026-09-15 08:00:00.000000',50),
(63,'TYPE_CODE_128',4,'2026-05-11 13:46:23.000000',1,NULL,NULL,NULL,1,1,1,0,'Piagam Instruktur Terbaik 2009',NULL,'FCY-260511-0012','REQUEST',3,'2026-09-15 14:39:01.116596',50),
(64,'TYPE_CODE_128',4,'2026-05-11 13:46:23.000000',1,NULL,NULL,NULL,1,1,1,0,'Piagam Instruktur Terbaik 2010',NULL,'FCY-260511-0013','REQUEST',3,'2026-09-15 14:55:28.420336',50),
(65,'TYPE_CODE_128',4,'2026-05-11 13:46:23.000000',1,NULL,'/images/products/80977e71-155a-424f-bde1-c90cc1a6b445.png','["/images/products/80977e71-155a-424f-bde1-c90cc1a6b445.png"]',1,0,1,0,'Skor Pelanggaran Tata Tertib',NULL,'FCY-260511-0014','REQUEST',3,'2026-09-15 08:00:00.000000',50),
(66,'TYPE_CODE_128',4,'2026-05-11 13:46:23.000000',1,NULL,NULL,NULL,1,1,1,0,'Piagam Mektel 2012',NULL,'FCY-260511-0015','REQUEST',3,'2026-09-15 14:55:27.006551',50),
(67,'TYPE_CODE_128',4,'2026-05-11 13:46:23.000000',2,NULL,NULL,NULL,2,1,1,0,'Piagam Mektel 2013',NULL,'FCY-260511-0016','REQUEST',3,'2026-09-15 14:55:25.413753',50),
(68,'TYPE_CODE_128',4,'2026-05-11 13:46:23.000000',1,NULL,'/images/products/d50b94cf-4b91-464e-b512-54625f50ea7a.png','["/images/products/d50b94cf-4b91-464e-b512-54625f50ea7a.png"]',1,0,1,0,'Struktur Task Force 2011',NULL,'FCY-260511-0017','REQUEST',3,'2026-09-15 08:00:00.000000',50),
(69,'TYPE_CODE_128',4,'2026-05-11 13:46:23.000000',1,NULL,'/images/products/f7217a92-c24c-4a63-9e37-88a11b07c299.png','["/images/products/f7217a92-c24c-4a63-9e37-88a11b07c299.png"]',1,0,1,0,'Photo Frame Kosong Hitam',NULL,'FCY-260511-0018','REQUEST',3,'2026-09-15 08:00:00.000000',50),
(70,'TYPE_CODE_128',6,'2026-05-11 13:46:23.000000',7,NULL,NULL,NULL,7,1,1,0,'Pulpen Corpu',NULL,'MHE-260511-0006','REQUEST',3,'2026-09-15 14:29:30.593975',50),
(71,'TYPE_CODE_128',3,'2026-05-11 13:46:23.000000',16,NULL,NULL,NULL,16,1,1,0,'Game Bambu Size 1 Merah',NULL,'GME-260511-0037','BORROW',3,'2026-09-15 14:38:27.573743',0),
(72,'TYPE_CODE_128',3,'2026-05-11 13:46:23.000000',16,NULL,NULL,NULL,16,1,1,0,'Game Bambu Size 2 Merah',NULL,'GME-260511-0038','BORROW',3,'2026-09-15 14:38:28.397245',0),
(73,'TYPE_CODE_128',3,'2026-05-11 13:46:23.000000',8,NULL,NULL,NULL,8,1,1,0,'Game Bambu Size 3 Merah',NULL,'GME-260511-0039','BORROW',3,'2026-09-15 14:38:29.131224',0),
(74,'TYPE_CODE_128',3,'2026-05-11 13:46:23.000000',8,NULL,NULL,NULL,8,1,1,0,'Game Bambu Size 4 Merah',NULL,'GME-260511-0040','BORROW',3,'2026-09-15 14:38:29.885116',0),
(75,'TYPE_CODE_128',3,'2026-05-11 13:46:23.000000',15,NULL,NULL,NULL,15,1,1,0,'Game Bambu Size 1 Biru',NULL,'GME-260511-0041','BORROW',3,'2026-09-15 14:38:30.641759',0),
(76,'TYPE_CODE_128',3,'2026-05-11 13:46:23.000000',16,NULL,NULL,NULL,16,1,1,0,'Game Bambu Size 2 Biru',NULL,'GME-260511-0042','BORROW',3,'2026-09-15 14:38:31.343108',0),
(77,'TYPE_CODE_128',3,'2026-05-11 13:46:23.000000',9,NULL,NULL,NULL,9,1,1,0,'Game Bambu Size 3 Biru',NULL,'GME-260511-0043','BORROW',3,'2026-09-15 14:38:38.333374',0),
(78,'TYPE_CODE_128',3,'2026-05-11 13:46:23.000000',8,NULL,NULL,NULL,8,1,1,0,'Game Bambu Size 4 Biru',NULL,'GME-260511-0044','BORROW',3,'2026-09-15 14:38:37.044783',0),
(79,'TYPE_CODE_128',4,'2026-05-11 13:46:23.000000',9,NULL,'images/products/2987bd3c-361b-49fc-9f52-51645cbc3d73.jpg','["/images/products/ziBLRils3QsuPxLkAC98Fs3eHlg5bClL7FXjXsV5.jpg"]',9,0,1,0,'Sertifikat PU 2017 with Frame',NULL,'FCY-260511-0020','REQUEST',3,'2026-09-15 08:00:00.000000',50),
(80,'TYPE_CODE_128',4,'2026-05-11 13:46:23.000000',5,NULL,NULL,NULL,5,1,NULL,0,'Bingkai',NULL,'FCY-260511-0023','REQUEST',3,'2026-09-15 14:55:04.091286',50),
(81,'TYPE_CODE_128',4,'2026-05-11 13:46:23.000000',2,NULL,'/images/products/ac461a9d-8df9-43d2-bedb-18060e46e33f.png','["/images/products/ac461a9d-8df9-43d2-bedb-18060e46e33f.png"]',2,0,1,0,'Karikatur Kampus Merdeka',NULL,'FCY-260511-0028','REQUEST',3,'2026-09-15 08:00:00.000000',50),
(82,'TYPE_CODE_128',4,'2026-05-11 13:46:23.000000',1,NULL,'/images/products/fd3138a1-ee58-4226-b0b9-69393050300e.png','["/images/products/fd3138a1-ee58-4226-b0b9-69393050300e.png"]',1,0,1,0,'Sertifikat sponsor',NULL,'FCY-260511-0029','REQUEST',3,'2026-09-15 08:00:00.000000',50),
(83,'TYPE_CODE_128',4,'2026-05-11 13:46:23.000000',3,NULL,'/images/products/9f2228c1-1bee-471b-83c1-1cdd48461f7c.png','["/images/products/9f2228c1-1bee-471b-83c1-1cdd48461f7c.png"]',3,0,1,0,'Karikatur Best Prime Mover PUDP 2021',NULL,'FCY-260511-0030','REQUEST',3,'2026-09-15 08:00:00.000000',50),
(84,'TYPE_CODE_128',3,'2026-05-11 13:46:23.000000',2,NULL,'images/products/1011778b-875d-41e2-b09d-62da06614f42.jpg','["images/products/1011778b-875d-41e2-b09d-62da06614f42.jpg"]',2,0,1,0,'How do you see it (Game)',NULL,'GME-260511-0045','BORROW',3,'2026-09-15 08:00:00.000000',0),
(85,'TYPE_CODE_128',3,'2026-05-11 13:46:23.000000',8,NULL,'images/products/f63a80a9-aebf-4e29-a6eb-ffea065bc559.jpg','["images/products/f63a80a9-aebf-4e29-a6eb-ffea065bc559.jpg"]',6,0,1,0,'Paradigm (Game)',NULL,'GME-260511-0046','BORROW',3,'2026-09-15 08:00:00.000000',0),
(86,'TYPE_CODE_128',3,'2026-05-11 13:46:23.000000',1,NULL,'images/products/ad8d1a15-20ff-4a76-9fe8-5f47477125d6.jpg','["images/products/ad8d1a15-20ff-4a76-9fe8-5f47477125d6.jpg"]',1,0,1,0,'SBS Challenge (Game)',NULL,'GME-260511-0047','BORROW',3,'2026-09-15 08:00:00.000000',0),
(87,'TYPE_CODE_128',3,'2026-05-11 13:46:23.000000',1,NULL,'/images/products/01da93be-a520-48ef-855a-00ba36881ab6.jpg','["/images/products/01da93be-a520-48ef-855a-00ba36881ab6.jpg", "/images/products/c8c647f2-4c17-4094-a240-276745c21ff7.jpg"]',1,0,1,0,'Productivity game',NULL,'GME-260511-0048','BORROW',3,'2026-09-15 08:00:00.000000',0),
(88,'TYPE_CODE_128',3,'2026-05-11 13:46:23.000000',2,NULL,NULL,NULL,2,1,1,0,'Guidance game',NULL,'GME-260511-0049','BORROW',3,'2026-09-15 14:38:35.610999',0),
(89,'TYPE_CODE_128',4,'2026-05-11 13:46:23.000000',1,NULL,'images/products/050aaba3-3805-4539-8f71-6ab4235b483d.jpg','["images/products/050aaba3-3805-4539-8f71-6ab4235b483d.jpg"]',1,0,1,0,'Time Keeper',NULL,'FCY-260511-0031','REQUEST',3,'2026-09-15 08:00:00.000000',50),
(90,'TYPE_CODE_128',3,'2026-05-11 13:46:23.000000',2,NULL,'/images/products/2bXVoSfOvfCbc4iccQD9xSDddPP9xJjlveVbhXfJ.jpg','["/images/products/2bXVoSfOvfCbc4iccQD9xSDddPP9xJjlveVbhXfJ.jpg"]',2,0,1,0,'Find a match game',NULL,'GME-260511-0050','BORROW',3,'2026-09-15 08:00:00.000000',0),
(91,'TYPE_CODE_128',3,'2026-05-11 13:46:23.000000',1,NULL,'/images/products/a1ff7e68-a806-436c-8dec-bc4a4ff5c396.png','["/images/products/a1ff7e68-a806-436c-8dec-bc4a4ff5c396.png"]',1,0,1,0,'Communicating for performance (Game)',NULL,'GME-260511-0051','BORROW',3,'2026-09-15 08:00:00.000000',0),
(92,'TYPE_CODE_128',3,'2026-05-11 13:46:23.000000',1,NULL,'images/products/f514ced3-a6af-4f70-8fd9-59bc8979d5a1.png','["images/products/f514ced3-a6af-4f70-8fd9-59bc8979d5a1.png"]',1,0,1,0,'Party pooper',NULL,'GME-260511-0052','BORROW',3,'2026-09-15 08:00:00.000000',0),
(93,'TYPE_CODE_128',3,'2026-05-11 13:46:23.000000',3,NULL,'/images/products/7ab31872-88df-494d-9a69-02f4623978b9.png','["/images/products/7ab31872-88df-494d-9a69-02f4623978b9.png"]',1,0,1,0,'Airport Controller (Game)',NULL,'GME-260511-0053','BORROW',3,'2026-09-15 08:00:00.000000',0),
(94,'TYPE_CODE_128',3,'2026-05-11 13:46:23.000000',2,NULL,'images/products/76771ffc-3bde-4a01-b5b2-423b2c9e83e1.jpg','["images/products/76771ffc-3bde-4a01-b5b2-423b2c9e83e1.jpg"]',2,0,1,0,'Puzzle balok',NULL,'GME-260511-0054','BORROW',3,'2026-09-15 08:00:00.000000',0),
(95,'TYPE_CODE_128',3,'2026-05-11 13:46:23.000000',7,NULL,'images/products/eb0840bb-164d-4362-8289-9ad412db08db.jpg','["images/products/eb0840bb-164d-4362-8289-9ad412db08db.jpg"]',7,0,1,0,'Category game',NULL,'GME-260511-0055','BORROW',3,'2026-09-15 08:00:00.000000',0),
(96,'TYPE_CODE_128',3,'2026-05-11 13:46:23.000000',6,NULL,'images/products/1eac8e33-6839-4331-8989-4461b07568fc.jpg','["images/products/1eac8e33-6839-4331-8989-4461b07568fc.jpg"]',6,0,1,0,'Colaboration game',NULL,'GME-260511-0056','BORROW',3,'2026-09-15 08:00:00.000000',0),
(97,'TYPE_CODE_128',3,'2026-05-11 13:46:23.000000',1,NULL,'images/products/1dd80f77-1b7e-4336-9cc3-eb3e26532df6.jpg','["images/products/1dd80f77-1b7e-4336-9cc3-eb3e26532df6.jpg"]',1,0,1,0,'Kartu cinta Indonesia',NULL,'GME-260511-0057','BORROW',3,'2026-09-15 08:00:00.000000',0),
(98,'TYPE_CODE_128',3,'2026-05-11 13:46:23.000000',6,NULL,'images/products/7bc7dd23-01ce-4f30-b1e5-b2eecb65add7.jpg','["images/products/7bc7dd23-01ce-4f30-b1e5-b2eecb65add7.jpg"]',6,0,1,0,'Puzzle jalan',NULL,'GME-260511-0058','BORROW',3,'2026-09-15 08:00:00.000000',0),
(99,'TYPE_CODE_128',3,'2026-05-11 13:46:23.000000',4,NULL,'images/products/b4af5cc4-83f8-483c-bc40-fb916b72c2ba.jpg','["images/products/b4af5cc4-83f8-483c-bc40-fb916b72c2ba.jpg"]',4,0,1,0,'Balon',NULL,'GME-260511-0059','BORROW',3,'2026-09-15 08:00:00.000000',0),
(100,'TYPE_CODE_128',3,'2026-05-11 13:46:23.000000',7,NULL,'/images/products/4889329b-dbd5-44e5-ac78-74166f264eb1.png','["/images/products/4889329b-dbd5-44e5-ac78-74166f264eb1.png"]',7,0,1,0,'The dangerous crossing',NULL,'GME-260511-0060','BORROW',3,'2026-09-15 08:00:00.000000',0),
(101,'TYPE_CODE_128',3,'2026-05-11 13:46:23.000000',1,NULL,'images/products/439ecc23-f0a8-48ba-80df-9a2bbe1f71cf.jpg','["images/products/439ecc23-f0a8-48ba-80df-9a2bbe1f71cf.jpg"]',1,0,1,0,'Lets play music (Game)',NULL,'GME-260511-0061','BORROW',3,'2026-09-15 08:00:00.000000',0);
INSERT INTO `products` (`id`,`barcode_type`,`category_id`,`created_at`,`current_stock`,`description`,`image`,`images`,`initial_stock`,`is_hidden`,`location_id`,`min_stock`,`name`,`position_image`,`sku`,`transaction_type`,`unit_id`,`updated_at`,`value`) VALUES
(102,'TYPE_CODE_128',3,'2026-05-11 13:46:23.000000',6,NULL,'images/products/3ad12342-7caf-4699-bd7b-1f1a04d3fd86.jpg','["images/products/3ad12342-7caf-4699-bd7b-1f1a04d3fd86.jpg"]',6,0,1,0,'Stack them up (Game)',NULL,'GME-260511-0062','BORROW',3,'2026-09-15 08:00:00.000000',0),
(103,'TYPE_CODE_128',3,'2026-05-11 13:46:23.000000',1,NULL,'images/products/9f2ae981-0060-4093-9ff3-9b1ec9a378cd.jpg','["images/products/9f2ae981-0060-4093-9ff3-9b1ec9a378cd.jpg"]',1,0,1,0,'Ethics game',NULL,'GME-260511-0063','BORROW',3,'2026-09-15 08:00:00.000000',0),
(104,'TYPE_CODE_128',3,'2026-05-11 13:46:23.000000',6,NULL,'images/products/3568eebc-0b01-4684-bfdc-31f842fc36a3.jpg','["images/products/3568eebc-0b01-4684-bfdc-31f842fc36a3.jpg"]',6,0,1,0,'Ketapel',NULL,'GME-260511-0064','BORROW',3,'2026-09-15 08:00:00.000000',0),
(105,'TYPE_CODE_128',3,'2026-05-11 13:46:23.000000',1,NULL,'/images/products/faddf499-b56f-4551-b876-699137ce4040.jpg','["/images/products/faddf499-b56f-4551-b876-699137ce4040.jpg"]',1,0,1,0,'Keyboard game',NULL,'GME-260511-0065','BORROW',3,'2026-09-15 08:00:00.000000',0),
(106,'TYPE_CODE_128',3,'2026-05-11 13:46:23.000000',3,NULL,'/images/products/563a1720-8e1f-4653-a3dd-0f4a933485af.png','["/images/products/563a1720-8e1f-4653-a3dd-0f4a933485af.png"]',1,0,1,0,'Out of my way (Game)',NULL,'GME-260511-0066','BORROW',3,'2026-09-15 08:00:00.000000',0),
(107,'TYPE_CODE_128',3,'2026-05-11 13:46:23.000000',1,NULL,'/images/products/72f0ed53-0eac-48fa-89d8-a9a867c0bc2c.png','["/images/products/72f0ed53-0eac-48fa-89d8-a9a867c0bc2c.png"]',1,0,1,0,'Uno jenga',NULL,'GME-260511-0067','BORROW',3,'2026-09-15 08:00:00.000000',0),
(109,'TYPE_CODE_128',3,'2026-05-11 13:46:23.000000',6,NULL,'images/products/3d82539d-3a3a-47bb-b6ac-7b9c295a134f.jpg','["images/products/3d82539d-3a3a-47bb-b6ac-7b9c295a134f.jpg"]',6,0,1,0,'Uang mainan',NULL,'GME-260511-0069','BORROW',3,'2026-09-15 08:00:00.000000',0),
(110,'TYPE_CODE_128',3,'2026-05-11 13:46:23.000000',1,NULL,'/images/products/80ec845e-272c-487b-b023-2c03b04db204.jpg','["/images/products/80ec845e-272c-487b-b023-2c03b04db204.jpg"]',1,0,1,0,'Papan challenge ombak',NULL,'GME-260511-0070','BORROW',3,'2026-09-15 08:00:00.000000',0),
(111,'TYPE_CODE_128',3,'2026-05-11 13:46:23.000000',23,NULL,'/images/products/michcKQcwIVglbgwVwZhuNqrxBwE5xuqOsw2w0aR.jpg','["/images/products/michcKQcwIVglbgwVwZhuNqrxBwE5xuqOsw2w0aR.jpg"]',23,0,1,0,'Devide et impera (Game)',NULL,'GME-260511-0071','BORROW',3,'2026-09-15 08:00:00.000000',0),
(112,'TYPE_CODE_128',3,'2026-05-11 13:46:23.000000',2,NULL,'images/products/256582ed-db3a-4915-aa2a-94c0aff24ca3.jpg','["images/products/256582ed-db3a-4915-aa2a-94c0aff24ca3.jpg"]',2,0,1,0,'Who grows what (Game)',NULL,'GME-260511-0072','BORROW',3,'2026-09-15 08:00:00.000000',0),
(113,'TYPE_CODE_128',3,'2026-05-11 13:46:23.000000',3,NULL,'/images/products/fe08cf14-db20-40bb-b47f-a09acf0d1a61.png','["/images/products/fe08cf14-db20-40bb-b47f-a09acf0d1a61.png"]',3,0,1,0,'Botol kaca',NULL,'GME-260511-0073','BORROW',3,'2026-09-15 08:00:00.000000',0),
(114,'TYPE_CODE_128',3,'2026-05-11 13:46:23.000000',1,NULL,'images/products/3110ff19-9f63-4d50-947f-e33733cd7e07.jpg','["images/products/3110ff19-9f63-4d50-947f-e33733cd7e07.jpg"]',1,0,1,0,'Human Leap',NULL,'GME-260511-0074','BORROW',3,'2026-09-15 08:00:00.000000',0),
(115,'TYPE_CODE_128',3,'2026-05-11 13:46:23.000000',1,NULL,NULL,NULL,1,1,1,0,'Ceforo challenge (Game)',NULL,'GME-260511-0075','BORROW',3,'2026-09-15 14:38:55.316826',0),
(116,'TYPE_CODE_128',3,'2026-05-11 13:46:23.000000',1,NULL,'/images/products/2tMW75ykRWWoV6B2q4PMTu5OP8qayScb27cOLU6t.jpg','["/images/products/2tMW75ykRWWoV6B2q4PMTu5OP8qayScb27cOLU6t.jpg"]',1,0,1,0,'Puzzle tetris',NULL,'GME-260511-0076','BORROW',3,'2026-09-15 08:00:00.000000',0),
(117,'TYPE_CODE_128',8,'2026-05-11 13:46:23.000000',1,NULL,NULL,NULL,1,1,1,0,'Tamborin kerincing',NULL,'MSK-260511-0002','BORROW',3,'2026-09-15 14:39:18.526574',0),
(118,'TYPE_CODE_128',3,'2026-05-11 13:46:23.000000',1,NULL,'/images/products/YKS0CHs1cJeX0FsrVaQFMvZCYLP0OAirscXlLsS9.jpg','["/images/products/YKS0CHs1cJeX0FsrVaQFMvZCYLP0OAirscXlLsS9.jpg"]',1,0,1,0,'Mainboard',NULL,'GME-260511-0077','BORROW',3,'2026-09-15 08:00:00.000000',0),
(119,'TYPE_CODE_128',8,'2026-05-11 13:46:23.000000',2,NULL,'/images/products/46kxifQTL6QWtn1VPw3NYR45Rw81CzwqOSqK78bH.jpg','["/images/products/46kxifQTL6QWtn1VPw3NYR45Rw81CzwqOSqK78bH.jpg"]',2,0,1,0,'Drum kecil',NULL,'MSK-260511-0003','BORROW',3,'2026-09-15 08:00:00.000000',0),
(120,'TYPE_CODE_128',8,'2026-05-11 13:46:23.000000',7,NULL,NULL,NULL,7,1,1,0,'Stick drum',NULL,'MSK-260511-0004','BORROW',3,'2026-09-15 14:39:19.956966',0),
(121,'TYPE_CODE_128',9,'2026-05-11 13:46:23.000000',4,NULL,'images/products/e3680bde-7ed5-4508-85cb-48c5e564b993.jpg','["images/products/e3680bde-7ed5-4508-85cb-48c5e564b993.jpg"]',4,0,1,0,'Cable manager',NULL,'ETK-260511-0001','BORROW',3,'2026-09-15 08:00:00.000000',0),
(122,'TYPE_CODE_128',9,'2026-05-11 13:46:23.000000',3,NULL,'images/products/8d67307c-ed6a-42ce-a1fa-ab8ce3436f79.jpg','["images/products/8d67307c-ed6a-42ce-a1fa-ab8ce3436f79.jpg"]',3,0,1,0,'Kabel gulungan',NULL,'ETK-260511-0002','BORROW',3,'2026-09-15 08:00:00.000000',0),
(123,'TYPE_CODE_128',4,'2026-05-11 13:46:23.000000',1,NULL,'images/products/c038ecc7-79f8-4b06-af07-7b9567fbba3e.jpg','["images/products/c038ecc7-79f8-4b06-af07-7b9567fbba3e.jpg"]',1,0,1,0,'Kawat gulungan',NULL,'FCY-260511-0032','REQUEST',3,'2026-09-15 08:00:00.000000',50),
(124,'TYPE_CODE_128',4,'2026-05-11 13:46:23.000000',5,NULL,'images/products/61e678cd-3425-4f2e-8303-d3aa448cfd97.jpg','["images/products/61e678cd-3425-4f2e-8303-d3aa448cfd97.jpg"]',5,0,1,0,'Akrilik papan - nama ruangan',NULL,'FCY-260511-0033','REQUEST',3,'2026-09-15 08:00:00.000000',50),
(125,'TYPE_CODE_128',4,'2026-05-11 13:46:23.000000',40,NULL,NULL,NULL,40,1,1,0,'Silinder paralon',NULL,'FCY-260511-0034','REQUEST',3,'2026-09-15 14:55:36.805140',50),
(126,'TYPE_CODE_128',4,'2026-05-11 13:46:23.000000',1,NULL,NULL,NULL,1,1,1,0,'Pipa & paralon',NULL,'FCY-260511-0035','REQUEST',3,'2026-09-15 14:55:35.767330',50),
(127,'TYPE_CODE_128',4,'2026-05-11 13:46:23.000000',1,NULL,'images/products/50118487-ee9a-4ba7-b89b-79fc8e125b22.jpg','["images/products/50118487-ee9a-4ba7-b89b-79fc8e125b22.jpg"]',1,0,1,0,'Canvas',NULL,'FCY-260511-0036','REQUEST',3,'2026-09-15 08:00:00.000000',50),
(128,'TYPE_CODE_128',4,'2026-05-11 13:46:23.000000',1,NULL,NULL,NULL,1,1,1,0,'Penghargaan Astra Virtual Playday',NULL,'FCY-260511-0037','REQUEST',3,'2026-09-15 14:55:33.544690',50),
(129,'TYPE_CODE_128',4,'2026-05-11 13:46:23.000000',1,NULL,'/images/products/904414f2-ab47-4bef-a0f5-4b160a61d532.png','["/images/products/904414f2-ab47-4bef-a0f5-4b160a61d532.png"]',1,0,1,0,'Penghargaan Astra Toll Road',NULL,'FCY-260511-0038','REQUEST',3,'2026-09-15 08:00:00.000000',50),
(130,'TYPE_CODE_128',3,'2026-05-11 13:46:23.000000',1,NULL,'/images/products/l4uh3qAaLxoqKJ0IVh3JNArVT4vWbVePnrzt2hoU.jpg','["/images/products/l4uh3qAaLxoqKJ0IVh3JNArVT4vWbVePnrzt2hoU.jpg"]',1,0,1,0,'Games Pie Face Showdown',NULL,'GME-260511-0078','BORROW',3,'2026-09-15 08:00:00.000000',0),
(131,'TYPE_CODE_128',4,'2026-05-11 13:46:23.000000',2,NULL,NULL,NULL,2,1,1,0,'Rangka X-Banner',NULL,'FCY-260511-0044','REQUEST',3,'2026-09-15 14:55:31.800782',50),
(132,'TYPE_CODE_128',4,'2026-05-11 13:46:23.000000',1,NULL,NULL,NULL,1,1,2,0,'Raket Tennis Yonex',NULL,'FCY-260511-0045','REQUEST',3,'2026-09-15 14:55:45.592943',50),
(133,'TYPE_CODE_128',4,'2026-05-11 13:46:23.000000',2,NULL,NULL,NULL,2,1,1,0,'Life Vest',NULL,'FCY-260511-0046','REQUEST',3,'2026-09-15 14:55:44.673435',50),
(134,'TYPE_CODE_128',6,'2026-05-11 13:46:23.000000',279,'','/images/products/c3957bc5-bb05-437e-a306-644ddb6e6e9f.png','["/images/products/c3957bc5-bb05-437e-a306-644ddb6e6e9f.png"]',279,0,2,0,'Gelang Corpu',NULL,'MHE-260511-0007','REQUEST',3,'2026-09-15 08:00:00.000000',50),
(135,'TYPE_CODE_128',4,'2026-05-11 13:46:23.000000',69,'','images/products/8ed36c09-c097-4531-b0b4-1f2063e6eab9.jpg','["images/products/8ed36c09-c097-4531-b0b4-1f2063e6eab9.jpg"]',69,0,1,0,'Gelas Plastik',NULL,'FCY-260511-0049','REQUEST',3,'2026-09-15 08:00:00.000000',50),
(136,'TYPE_CODE_128',4,'2026-05-11 13:46:23.000000',98,'','images/products/c93cdbea-7efc-419b-94af-08568b686284.jpg','["images/products/c93cdbea-7efc-419b-94af-08568b686284.jpg"]',98,0,1,0,'Cup',NULL,'FCY-260511-0050','REQUEST',3,'2026-09-15 08:00:00.000000',50),
(137,'TYPE_CODE_128',4,'2026-05-11 13:46:23.000000',11,'','images/products/69104e83-cc7c-4b65-8aa2-fcab70d7f67a.jpg','["images/products/69104e83-cc7c-4b65-8aa2-fcab70d7f67a.jpg"]',11,0,1,0,'Benang',NULL,'FCY-260511-0051','REQUEST',22,'2026-09-15 08:00:00.000000',50),
(138,'TYPE_CODE_128',4,'2026-05-11 13:46:23.000000',5,NULL,'images/products/787a6bb4-9846-44cd-a40e-e8f5419df25c.jpg','["images/products/787a6bb4-9846-44cd-a40e-e8f5419df25c.jpg"]',5,0,1,0,'Tali tambang putih',NULL,'FCY-260511-0052','REQUEST',3,'2026-09-15 08:00:00.000000',50),
(139,'TYPE_CODE_128',4,'2026-05-11 13:46:23.000000',4,NULL,'images/products/4e742f1c-18dd-41ef-aff0-bd1153d46c44.jpg','["images/products/4e742f1c-18dd-41ef-aff0-bd1153d46c44.jpg"]',4,0,1,0,'Pita Dekorasi',NULL,'FCY-260511-0053','REQUEST',3,'2026-09-15 08:00:00.000000',50),
(140,'TYPE_CODE_128',4,'2026-05-11 13:46:23.000000',5,NULL,'images/products/a0aed741-cb88-4473-af12-a518ebc94d58.jpg','["images/products/a0aed741-cb88-4473-af12-a518ebc94d58.jpg"]',5,0,1,0,'Kancing',NULL,'FCY-260511-0054','REQUEST',23,'2026-09-15 08:00:00.000000',50),
(141,'TYPE_CODE_128',4,'2026-05-11 13:46:23.000000',1,NULL,NULL,NULL,1,1,1,0,'Jarum benang',NULL,'FCY-260511-0055','REQUEST',3,'2026-09-15 14:55:42.634390',50),
(142,'TYPE_CODE_128',3,'2026-05-11 13:46:23.000000',23,NULL,'images/products/5ac6e8cc-cc8d-4078-a092-4b18c28366d2.jpg','["images/products/5ac6e8cc-cc8d-4078-a092-4b18c28366d2.jpg"]',23,0,1,0,'Hulahop warna besar',NULL,'GME-260511-0080','BORROW',3,'2026-09-15 08:00:00.000000',0),
(143,'TYPE_CODE_128',3,'2026-05-11 13:46:23.000000',5,NULL,'images/products/a918aae2-24fb-4084-8e24-506bcc980c7b.jpg','["images/products/a918aae2-24fb-4084-8e24-506bcc980c7b.jpg"]',5,0,1,0,'Lilin malam',NULL,'GME-260511-0081','BORROW',3,'2026-09-15 08:00:00.000000',0),
(144,'TYPE_CODE_128',4,'2026-05-11 13:46:23.000000',1,NULL,'images/products/3940831c-7e35-4e61-9176-b068f0b01de7.jpg','["images/products/3940831c-7e35-4e61-9176-b068f0b01de7.jpg"]',1,0,1,0,'Karet',NULL,'FCY-260511-0056','REQUEST',3,'2026-09-15 08:00:00.000000',50),
(145,'TYPE_CODE_128',6,'2026-05-11 13:46:23.000000',4,NULL,NULL,NULL,4,1,2,0,'Kipas Handheld AHEMCEKECE',NULL,'MHE-260511-0009','REQUEST',3,'2026-09-15 14:29:39.843090',50),
(146,'TYPE_CODE_128',6,'2026-05-11 13:46:23.000000',2,NULL,NULL,NULL,2,1,2,0,'Totebag AHEMCEKECE',NULL,'MHE-260511-0010','REQUEST',3,'2026-09-15 14:29:38.677919',50),
(147,'TYPE_CODE_128',3,'2026-05-11 13:46:23.000000',42,NULL,'/images/products/pMsTfBV4xfTgq8Zh7zL7814bPpAVQywXxf4Ahfqz.jpg','["/images/products/pMsTfBV4xfTgq8Zh7zL7814bPpAVQywXxf4Ahfqz.jpg"]',42,0,1,0,'Chips Karambol',NULL,'GME-260511-0082','BORROW',3,'2026-09-15 08:00:00.000000',0),
(148,'TYPE_CODE_128',3,'2026-05-11 13:46:23.000000',1,NULL,'/images/products/EE27aXrspLuCkBgAKjgLfO0vxTkRSTEgimM1QsaF.jpg','["/images/products/EE27aXrspLuCkBgAKjgLfO0vxTkRSTEgimM1QsaF.jpg"]',1,0,1,0,'Holahoop Kecil',NULL,'GME-260511-0083','BORROW',3,'2026-09-15 08:00:00.000000',0),
(149,'TYPE_CODE_128',4,'2026-05-11 13:46:23.000000',4,NULL,'/images/products/1a337488-01cf-4f3c-b69f-e25b648c9609.png','["/images/products/1a337488-01cf-4f3c-b69f-e25b648c9609.png"]',4,0,1,0,'Cooking Gas Can',NULL,'FCY-260511-0057','REQUEST',3,'2026-09-15 08:00:00.000000',50),
(151,'TYPE_CODE_128',6,'2026-05-11 13:46:23.000000',94,'','/images/products/4dO3o7jk4h8AAwTE0MtqVAsBATECRbalrBA9vF61.jpg','["/images/products/4dO3o7jk4h8AAwTE0MtqVAsBATECRbalrBA9vF61.jpg"]',94,0,4,0,'Sweater UT',NULL,'MHE-260511-0014','REQUEST',3,'2026-09-15 08:00:00.000000',50),
(152,'TYPE_CODE_128',6,'2026-05-11 13:46:23.000000',193,'','/images/products/ymVgSipIGBtEA6XLhpQMFbYbhITtaCCCw9xN0PTz.jpg','["/images/products/ymVgSipIGBtEA6XLhpQMFbYbhITtaCCCw9xN0PTz.jpg"]',193,0,4,0,'Tumbler Plastik UT Smart',NULL,'MHE-260511-0016','REQUEST',3,'2026-09-15 09:43:34.003671',50),
(153,'TYPE_CODE_128',6,'2026-05-11 13:46:23.000000',7,NULL,NULL,NULL,7,1,4,0,'Keranjang Anyaman',NULL,'MHE-260511-0018','REQUEST',3,'2026-09-15 14:29:36.407687',50);
INSERT INTO `products` (`id`,`barcode_type`,`category_id`,`created_at`,`current_stock`,`description`,`image`,`images`,`initial_stock`,`is_hidden`,`location_id`,`min_stock`,`name`,`position_image`,`sku`,`transaction_type`,`unit_id`,`updated_at`,`value`) VALUES
(154,'TYPE_CODE_128',4,'2026-05-11 13:46:23.000000',3,NULL,'/images/products/RU1FW4EPxjCEI5QO3jjE6JyibUEGFErBlfyb0us6.jpg','["/images/products/RU1FW4EPxjCEI5QO3jjE6JyibUEGFErBlfyb0us6.jpg", "/images/products/VrD5WCm5a1C63yGbfF2u6QYwVMJ87kqYXVQ6YFWJ.jpg", "/images/products/5KvD4rwbFP1OQkbAw87a7KyDChgJblBpin6koDw2.jpg", "/images/products/cRBAWsnGT2MNbL9D8TtzCj6rCFW4eWstFXHB58AE.jpg"]',3,0,4,0,'Good Detectors',NULL,'FCY-260511-0058','REQUEST',3,'2026-09-15 08:00:00.000000',50),
(155,'TYPE_CODE_128',6,'2026-05-11 13:46:23.000000',14,NULL,'/images/products/95763618-84ef-43f8-af40-cfc24015ee63.jpg','["/images/products/95763618-84ef-43f8-af40-cfc24015ee63.jpg", "/images/products/e066c0a7-94cf-4004-a8aa-8d18bd55bb40.jpg"]',14,0,4,0,'Rompi PU 2025',NULL,'MHE-260511-0020','REQUEST',3,'2026-09-15 08:00:00.000000',50),
(156,'TYPE_CODE_128',6,'2026-05-11 13:46:23.000000',180,'','/images/products/9w4qRI6MNgZ0kKxO1paGfJmby70g7MNAIdJIIwK3.jpg','["/images/products/9w4qRI6MNgZ0kKxO1paGfJmby70g7MNAIdJIIwK3.jpg"]',180,0,4,0,'Jersey UT',NULL,'MHE-260511-0021','REQUEST',3,'2026-09-15 08:00:00.000000',50),
(157,'TYPE_CODE_128',6,'2026-05-11 13:46:23.000000',856,'','/images/products/564fb621-8cb1-4f4c-a9c6-18cb82828660.jpg','["/images/products/564fb621-8cb1-4f4c-a9c6-18cb82828660.jpg", "/images/products/2c3e992b-21dc-468e-af3d-ea63794ea767.jpg"]',856,0,4,0,'ID Card SET PLASTIK',NULL,'MHE-260511-0022','REQUEST',3,'2026-09-15 15:19:17.504774',50),
(158,'TYPE_CODE_128',6,'2026-05-11 13:46:23.000000',124,'','/images/products/f463a113-44b1-4854-a4ea-8d9a0752f962.jpeg','["/images/products/f463a113-44b1-4854-a4ea-8d9a0752f962.jpeg"]',124,0,4,0,'ID Card Besi tali',NULL,'MHE-260511-0023','REQUEST',3,'2026-09-17 11:08:28.177447',50),
(159,'TYPE_CODE_128',6,'2026-05-11 13:46:23.000000',897,'','/images/products/f0875326-e944-435e-965a-a90ef5908e99.jpg','["/images/products/f0875326-e944-435e-965a-a90ef5908e99.jpg"]',897,0,4,0,'ID Card Holder',NULL,'MHE-260511-0024','REQUEST',3,'2026-09-15 15:11:32.704991',50),
(160,'TYPE_CODE_128',6,'2026-05-11 13:46:24.000000',7,'','/images/products/06f0e668-e83f-4b11-8bee-d14a94b38012.png','["/images/products/06f0e668-e83f-4b11-8bee-d14a94b38012.png", "/images/products/99fe4a85-6708-461b-9f9c-eb0bae7fd4c3.png"]',7,0,4,0,'Buku Batubara Indonesia',NULL,'MHE-260511-0026','REQUEST',3,'2026-09-15 10:47:18.152633',50),
(161,'TYPE_CODE_128',6,'2026-05-11 13:46:24.000000',5,NULL,'/images/products/aS09T1ym2S5miKgmLkTj7R263Jt6Wyfn7tbLQMlf.jpg','["/images/products/aS09T1ym2S5miKgmLkTj7R263Jt6Wyfn7tbLQMlf.jpg"]',5,0,4,0,'Merch Assessor - PB Baseus',NULL,'MHE-260511-0031','REQUEST',3,'2026-09-15 08:00:00.000000',50),
(162,'TYPE_CODE_128',6,'2026-05-11 13:46:24.000000',20,NULL,'/images/products/MSeFMzMm2Z1f01p0RgN3ew2Fe5UgIDQQJZ1hOKqX.jpg','["/images/products/MSeFMzMm2Z1f01p0RgN3ew2Fe5UgIDQQJZ1hOKqX.jpg"]',20,0,4,0,'Merch Assessor - TWS Baseus',NULL,'MHE-260511-0032','REQUEST',3,'2026-09-15 08:00:00.000000',50),
(163,'TYPE_CODE_128',4,'2026-05-11 13:46:24.000000',20,NULL,'/images/products/a9b13425-e88f-4dbf-8f6d-9a321cad5ddc.png','["/images/products/a9b13425-e88f-4dbf-8f6d-9a321cad5ddc.png"]',20,0,4,0,'Amplop Bubble',NULL,'FCY-260511-0059','REQUEST',3,'2026-09-15 08:00:00.000000',50),
(164,'TYPE_CODE_128',3,'2026-05-11 13:46:24.000000',16,NULL,NULL,NULL,16,1,2,0,'Puzzle Kayu',NULL,'GME-260511-0089','BORROW',3,'2026-09-15 14:38:07.903085',0),
(165,'TYPE_CODE_128',10,'2026-05-11 13:46:24.000000',2,'','/images/products/1c136a73-fa80-440a-a73d-e1e51576e5ca.jpg','["/images/products/1c136a73-fa80-440a-a73d-e1e51576e5ca.jpg", "/images/products/955b0b52-d3d3-4572-9068-e27216dcc972.jpg"]',2,0,12,0,'Videomic Rode',NULL,'ETK-260511-0013','BORROW',20,'2026-09-15 10:11:43.487308',0),
(166,'TYPE_CODE_128',6,'2026-05-11 13:46:23.000000',150,NULL,'/images/products/aObBuQFVHxEkNi17CtlIu3mnPT49HOnmBNMD8OFX.jpg','["/images/products/aObBuQFVHxEkNi17CtlIu3mnPT49HOnmBNMD8OFX.jpg", "/images/products/ceuQ2P6dcE8Ro4Sd97ulhldhS8i7ub5Cv4m06sWb.jpg"]',134,0,4,0,'Baju Polo',NULL,'MHE-260511-0033','REQUEST',3,'2026-09-15 08:00:00.000000',50),
(167,'TYPE_CODE_128',6,'2026-05-11 13:46:23.000000',74,'','/images/products/HZpVxqrwZZOE9xef7B8aYouG1q7N4Lt0XzEq33LK.jpg','["/images/products/HZpVxqrwZZOE9xef7B8aYouG1q7N4Lt0XzEq33LK.jpg"]',74,0,4,0,'Kemeja UT',NULL,'MHE-260511-0035','REQUEST',3,'2026-09-15 08:00:00.000000',50),
(168,'TYPE_CODE_128',6,'2026-05-11 13:46:23.000000',17,'','/images/products/e5a05cda-23d9-4dab-b9a6-42013007d511.jpg','["/images/products/e5a05cda-23d9-4dab-b9a6-42013007d511.jpg"]',17,0,4,0,'Kaos UT',NULL,'MHE-260511-0036','REQUEST',3,'2026-09-15 09:40:56.772481',50),
(169,'TYPE_CODE_128',6,'2026-05-11 13:46:23.000000',4,NULL,'/images/products/8jZaNApx2sjjOOF4A6sJCBwn54J1HvdX5CiqAtm1.jpg','["/images/products/8jZaNApx2sjjOOF4A6sJCBwn54J1HvdX5CiqAtm1.jpg"]',4,0,4,0,'Merch Assessment - Tumbler Corkcilcke',NULL,'MHE-260511-0037','REQUEST',3,'2026-09-15 08:00:00.000000',50),
(170,'TYPE_CODE_128',6,'2026-09-14 16:00:00.000000',13,'','/images/products/0f3ce834-c3b9-49d7-871a-f828c98e331f.png','["/images/products/0f3ce834-c3b9-49d7-871a-f828c98e331f.png"]',13,0,4,0,'Tumbler Stainless UT Smart',NULL,'MHE-260914-0001','REQUEST',3,'2026-09-15 09:48:52.773390',0),
(171,'TYPE_CODE_128',6,'2026-09-14 16:00:00.000000',44,'','/images/products/5f445de8-08a6-4827-a74f-e3b28d830001.jpg','["/images/products/5f445de8-08a6-4827-a74f-e3b28d830001.jpg", "/images/products/bd89867f-82cd-494c-b006-e22addb5cec2.png"]',44,0,4,0,'Gift AFLP',NULL,'MHE-260914-0002','REQUEST',3,'2026-09-15 14:07:34.036242',0),
(172,'TYPE_CODE_128',6,'2026-09-14 16:00:00.000000',93,'','/images/products/7d32601b-3c2e-4f44-b328-a0bbb74b9011.jpg','["/images/products/7d32601b-3c2e-4f44-b328-a0bbb74b9011.jpg", "/images/products/c9742dc5-baee-4afc-954b-ca3d5050a663.jpg", "/images/products/37f4d7dd-0505-4dd9-86c3-b1aa1d40ff1d.png"]',93,0,4,0,'Gift AFLP MENTOR',NULL,'MHE-260914-0003','REQUEST',3,'2026-09-15 14:09:49.888885',0),
(173,'TYPE_CODE_128',6,'2026-09-14 16:00:00.000000',60,'','/images/products/99c146dd-240c-4a48-be77-d346259708e6.png','["/images/products/99c146dd-240c-4a48-be77-d346259708e6.png"]',60,0,4,0,'Box Hitam tebal corpu( Tumbler + notebook + pena )',NULL,'MHE-260914-0004','REQUEST',3,'2026-09-15 09:50:08.954064',0),
(174,'TYPE_CODE_128',6,'2026-09-14 16:00:00.000000',19,'','/images/products/6e4212f2-69a7-43e6-bdaa-bbb4f606a51f.png','["/images/products/6e4212f2-69a7-43e6-bdaa-bbb4f606a51f.png"]',19,0,4,0,'Box Hitam tipis corpu( pouch kulit + payung )',NULL,'MHE-260914-0005','REQUEST',3,'2026-09-15 14:10:40.600494',0),
(175,'TYPE_CODE_128',6,'2026-09-14 16:00:00.000000',6,NULL,NULL,NULL,6,1,4,0,'Box Hitam paling kecil corpu ( Note book )',NULL,'MHE-260914-0006','REQUEST',3,'2026-09-15 14:21:48.901288',0),
(176,'TYPE_CODE_128',6,'2026-09-14 16:00:00.000000',40,'','/images/products/ab95e525-2370-403a-bd33-94a50dac238a.png','["/images/products/ab95e525-2370-403a-bd33-94a50dac238a.png"]',40,0,4,0,'Box Hitam panjang tipis corpu ( laptop sleep + e-money )',NULL,'MHE-260914-0007','REQUEST',3,'2026-09-15 14:11:01.836406',0),
(178,'TYPE_CODE_128',6,'2026-09-14 16:00:00.000000',22,'','/images/products/913cc4f8-459f-4797-86de-319b7252de79.jpg','["/images/products/913cc4f8-459f-4797-86de-319b7252de79.jpg", "/images/products/e95e80d2-5384-4f7c-b0e1-cc43c722e20b.jpg"]',22,0,4,0,'Box Coffe set',NULL,'MHE-260914-0009','REQUEST',3,'2026-09-15 14:04:56.735624',0),
(179,'TYPE_CODE_128',6,'2026-09-14 16:00:00.000000',44,'','/images/products/da85109c-c326-45c5-bffd-9bf16ccb250d.png','["/images/products/da85109c-c326-45c5-bffd-9bf16ccb250d.png"]',44,0,4,0,'Kipas Portabel Corpu hitam',NULL,'MHE-260914-0010','REQUEST',3,'2026-09-15 13:58:16.371890',0),
(180,'TYPE_CODE_128',6,'2026-09-14 16:00:00.000000',45,'','/images/products/098de169-cd85-4502-aeed-403732891a00.jpg','["/images/products/098de169-cd85-4502-aeed-403732891a00.jpg", "/images/products/c15a25e0-169c-4a99-a6f2-decfc55e8af6.png"]',45,0,4,0,'Buku tulis UT SMART',NULL,'MHE-260914-0011','REQUEST',3,'2026-09-15 10:44:53.116605',0),
(181,'TYPE_CODE_128',6,'2026-09-14 16:00:00.000000',34,'','/images/products/7d811efb-9eeb-4853-aaf4-44fae786d987.jpg','["/images/products/7d811efb-9eeb-4853-aaf4-44fae786d987.jpg"]',34,0,4,0,'Tumbler besi United Tractor astra',NULL,'MHE-260914-0012','REQUEST',3,'2026-09-15 09:47:31.433521',0),
(182,'TYPE_CODE_128',10,'2026-09-14 16:00:00.000000',2,'','/images/products/6d02cf33-6d68-473c-ab16-5ba3f5109b96.jpg','["/images/products/6d02cf33-6d68-473c-ab16-5ba3f5109b96.jpg", "/images/products/9aed7b52-a9ed-4586-8bd1-6ed6767a976c.jpg"]',2,0,12,0,'Handcam Sony',NULL,'AST-260914-0001','BORROW',20,'2026-09-15 10:09:44.230706',0),
(183,'TYPE_CODE_128',10,'2026-09-14 16:00:00.000000',1,'','/images/products/eef65f48-b4ee-441e-adfd-33b3d2ad2339.png','["/images/products/eef65f48-b4ee-441e-adfd-33b3d2ad2339.png"]',1,0,12,0,'Canon Lightning',NULL,'AST-260914-0002','BORROW',20,'2026-09-15 14:54:03.784918',0),
(184,'TYPE_CODE_128',10,'2026-09-14 16:00:00.000000',1,'','/images/products/e490de60-591d-4ed1-b455-b9540cd86d69.jpg','["/images/products/e490de60-591d-4ed1-b455-b9540cd86d69.jpg"]',1,0,12,0,'Canon G1X Camera',NULL,'AST-260914-0003','BORROW',20,'2026-09-15 14:48:36.446041',0),
(185,'TYPE_CODE_128',10,'2026-09-14 16:00:00.000000',2,'','/images/products/aa2852c7-f018-4b91-a039-860d228a6ec9.jpg','["/images/products/aa2852c7-f018-4b91-a039-860d228a6ec9.jpg", "/images/products/6c9a7d77-d828-45d0-8f23-5aee46f745cd.jpg"]',2,0,12,0,'Mavic Mini',NULL,'AST-260914-0004','BORROW',20,'2026-09-15 14:52:07.968009',0),
(186,'TYPE_CODE_128',10,'2026-09-14 16:00:00.000000',2,'','/images/products/6e08285a-04f1-4e18-b2f0-62d1a3b7a246.jpg','["/images/products/6e08285a-04f1-4e18-b2f0-62d1a3b7a246.jpg", "/images/products/76ae1a16-0c2e-40a2-a50f-a0a5af7beace.jpg", "/images/products/4903a66b-b009-415b-8484-ad09f8d3cbd7.jpg"]',2,0,12,0,'New Mini Master Godox',NULL,'AST-260914-0005','BORROW',20,'2026-09-15 10:10:08.033081',0),
(187,'TYPE_CODE_128',10,'2026-09-14 16:00:00.000000',2,'','/images/products/3e548e8a-b006-4133-b27e-90753b73346d.jpg','["/images/products/3e548e8a-b006-4133-b27e-90753b73346d.jpg", "/images/products/c6093ef6-a6fa-4083-bfde-abe2344db86d.jpg"]',2,0,12,0,'Nintendo Ringfit',NULL,'AST-260914-0006','BORROW',20,'2026-09-15 09:30:33.572644',50),
(188,'TYPE_CODE_128',10,'2026-09-14 16:00:00.000000',1,'','/images/products/ea45e08b-b79f-4bb1-aae3-6bf291cdea5a.jpg','["/images/products/ea45e08b-b79f-4bb1-aae3-6bf291cdea5a.jpg", "/images/products/e8808f52-6440-4a09-a2c8-c5e29acbb576.jpg", "/images/products/e47ae294-3cf2-4dcf-aa31-3c7c43a5817d.jpg"]',1,0,12,0,'Asus Zenbeam S2',NULL,'AST-260914-0007','BORROW',20,'2026-09-15 14:47:36.062164',0),
(189,'TYPE_CODE_128',10,'2026-09-14 16:00:00.000000',2,'','/images/products/668c8e55-4447-4097-91e1-734dfc77bcfa.jpg','["/images/products/668c8e55-4447-4097-91e1-734dfc77bcfa.jpg", "/images/products/492d5737-75c6-4633-b0ec-0dfa7adf2750.jpg", "/images/products/8b2d5b16-1c2c-4e98-8258-0faf1a9d7d64.jpg"]',2,0,12,0,'Professional Tripod Zoomei',NULL,'AST-260914-0008','BORROW',20,'2026-09-15 11:33:57.813483',0),
(190,'TYPE_CODE_128',10,'2026-09-14 16:00:00.000000',3,'','/images/products/6cba08d8-6715-4855-bb3f-4bad1aa9d05c.jpg','["/images/products/6cba08d8-6715-4855-bb3f-4bad1aa9d05c.jpg", "/images/products/ec11df42-bcfc-4a47-b42c-549163109169.jpg"]',3,0,12,0,'Mic n Stand Podcast',NULL,'AST-260914-0009','BORROW',20,'2026-09-15 10:11:14.336691',0),
(191,'TYPE_CODE_128',10,'2026-09-14 16:00:00.000000',2,'','/images/products/d8b5553c-729b-4431-83a4-44dfb94be003.jpg','["/images/products/d8b5553c-729b-4431-83a4-44dfb94be003.jpg", "/images/products/a2abefdc-4011-41bc-80a0-86dcab8f2521.jpg", "/images/products/39eaac5b-2df4-49d5-9285-95084b45884e.jpg", "/images/products/805601fd-d7d1-4a91-ba37-e96821777133.jpg"]',2,0,12,0,'Alctron',NULL,'AST-260914-0010','BORROW',20,'2026-09-15 10:10:56.212720',0),
(192,'TYPE_CODE_128',10,'2026-09-14 16:00:00.000000',2,'','/images/products/73b939ea-9e2c-45e5-97f1-6758dd03b263.jpeg','["/images/products/73b939ea-9e2c-45e5-97f1-6758dd03b263.jpeg", "/images/products/409a5644-1c5e-4c4e-9438-e77c5e17bc99.jpeg", "/images/products/36eb7f91-a77f-4cb7-857b-bbc217413849.jpeg"]',2,0,13,0,'Nintendo Switch',NULL,'AST-260914-0011','BORROW',3,'2026-09-15 13:56:57.560815',0),
(193,'TYPE_CODE_128',10,'2026-09-14 16:00:00.000000',4,'','/images/products/a473e39e-945a-4daa-b841-1956dec7bf93.png','["/images/products/a473e39e-945a-4daa-b841-1956dec7bf93.png"]',4,0,13,0,'Xiaomi Smart Band 9 (NEW)',NULL,'AST-260914-0012','BORROW',3,'2026-09-15 13:57:39.883433',0),
(194,'TYPE_CODE_128',10,'2026-09-14 16:00:00.000000',1,'','/images/products/6b809046-df38-45a5-ad46-03f7061a7954.jpg','["/images/products/6b809046-df38-45a5-ad46-03f7061a7954.jpg"]',1,0,13,0,'Garmin Forerunner 55 (NEW)',NULL,'AST-260914-0013','BORROW',3,'2026-09-15 11:35:46.370086',0),
(195,'TYPE_CODE_128',10,'2026-09-14 16:00:00.000000',1,'','/images/products/af8051a7-0479-43dc-aadb-f0b7717f5240.png','["/images/products/af8051a7-0479-43dc-aadb-f0b7717f5240.png"]',1,0,13,0,'Samsung Galaxy Watch 4 (NEW)',NULL,'AST-260914-0014','BORROW',3,'2026-09-15 11:35:59.424630',0),
(196,'TYPE_CODE_128',10,'2026-09-14 16:00:00.000000',1,'','/images/products/5336322b-efc0-4e04-adae-31e8ef16153c.png','["/images/products/5336322b-efc0-4e04-adae-31e8ef16153c.png", "/images/products/733ebd20-a6d8-44d7-bccc-0e7ce4cfd2b8.png"]',1,0,13,0,'iPad 9 Gen 2',NULL,'AST-260914-0015','BORROW',3,'2026-09-15 14:13:44.531955',0),
(197,'TYPE_CODE_128',10,'2026-09-14 16:00:00.000000',2,'','/images/products/06c52a27-1aac-4507-bcd2-35d90101563a.png','["/images/products/06c52a27-1aac-4507-bcd2-35d90101563a.png", "/images/products/0ec6a3a1-aabc-45e1-897e-3e653ed41409.png"]',2,0,13,0,'iPad 9 Gen 2 (NEW)',NULL,'AST-260914-0016','BORROW',3,'2026-09-15 14:14:02.578896',0),
(198,'TYPE_CODE_128',10,'2026-09-14 16:00:00.000000',1,'','/images/products/914341ff-650f-4e27-b1d4-c8d571752565.png','["/images/products/914341ff-650f-4e27-b1d4-c8d571752565.png", "/images/products/41bfffd2-1f6a-402c-aa73-a301fb0a9129.png"]',1,0,13,0,'Dji Mini 2 (NEW)',NULL,'AST-260914-0017','BORROW',3,'2026-09-15 14:25:03.839935',0),
(199,'TYPE_CODE_128',10,'2026-09-14 16:00:00.000000',1,'','/images/products/6a5ae825-6a9e-4e94-a9f7-8fdad669ba54.png','["/images/products/6a5ae825-6a9e-4e94-a9f7-8fdad669ba54.png", "/images/products/5ed7e04d-dc9b-4d11-b9f4-110750843f6d.png"]',1,0,13,0,'GoPro Hero 9 Black (NEW)',NULL,'AST-260914-0018','BORROW',3,'2026-09-15 11:36:16.590513',0),
(200,'TYPE_CODE_128',10,'2026-09-14 16:00:00.000000',2,'','/images/products/057e5fb0-561c-416a-a9fe-88d317d12b22.png','["/images/products/057e5fb0-561c-416a-a9fe-88d317d12b22.png", "/images/products/7311b38a-3488-422a-9902-bae718166733.png"]',2,0,13,0,'Sony A6000 (NEW)',NULL,'AST-260914-0019','BORROW',3,'2026-09-15 14:01:44.046362',0),
(201,'TYPE_CODE_128',10,'2026-09-14 16:00:00.000000',4,'','/images/products/cd3e273b-4a44-4dab-b7eb-9b7e4fd0137c.png','["/images/products/cd3e273b-4a44-4dab-b7eb-9b7e4fd0137c.png"]',4,0,13,0,'GoPro Frisbee (NEW)',NULL,'AST-260914-0020','BORROW',3,'2026-09-15 11:36:36.194907',0),
(202,'TYPE_CODE_128',10,'2026-09-14 16:00:00.000000',1,'','/images/products/16544b53-214f-42ad-a4ea-e0312284e1b0.png','["/images/products/16544b53-214f-42ad-a4ea-e0312284e1b0.png", "/images/products/450e202d-9060-4adb-92cb-3d74695a4bdf.png"]',1,0,13,0,'Sony A5100 (NEW)',NULL,'AST-260914-0021','BORROW',3,'2026-09-15 14:02:27.586267',0),
(203,'TYPE_CODE_128',10,'2026-09-14 16:00:00.000000',1,'','/images/products/520fc072-4095-4e4e-a229-08c571939c4f.jpg','["/images/products/520fc072-4095-4e4e-a229-08c571939c4f.jpg"]',1,0,13,0,'Dji Pocket 2 (NEW)',NULL,'AST-260914-0022','BORROW',3,'2026-09-15 14:40:41.324723',0),
(204,'TYPE_CODE_128',10,'2026-09-14 16:00:00.000000',1,'','/images/products/33573989-f3c0-4acd-a59a-ccd35586d8c1.png','["/images/products/33573989-f3c0-4acd-a59a-ccd35586d8c1.png", "/images/products/b16d6d4d-9b63-4c8f-b359-1ff12092d92d.png"]',1,0,13,0,'iPad 10 Gen 2',NULL,'AST-260914-0023','BORROW',3,'2026-09-15 14:14:18.180503',0);
INSERT INTO `products` (`id`,`barcode_type`,`category_id`,`created_at`,`current_stock`,`description`,`image`,`images`,`initial_stock`,`is_hidden`,`location_id`,`min_stock`,`name`,`position_image`,`sku`,`transaction_type`,`unit_id`,`updated_at`,`value`) VALUES
(205,'TYPE_CODE_128',10,'2026-09-14 16:00:00.000000',1,'','/images/products/3a05d9a1-3d7a-4278-9103-8caba561049f.png','["/images/products/3a05d9a1-3d7a-4278-9103-8caba561049f.png"]',1,0,13,0,'Godox studio flash trigger',NULL,'AST-260914-0024','BORROW',3,'2026-09-15 14:41:36.479162',0),
(207,'TYPE_CODE_128',10,'2026-09-14 16:00:00.000000',3,'','/images/products/6aaf7453-0c5e-42ee-9843-fb887a317c03.png','["/images/products/6aaf7453-0c5e-42ee-9843-fb887a317c03.png", "/images/products/7ba9f634-a10b-4b14-ac85-19545d1e51ad.png", "/images/products/64c1e619-366a-4f00-bb1f-39df519e1a19.png"]',3,0,13,0,'hardisk seagate 1 tb hdd & case',NULL,'AST-260914-0026','BORROW',3,'2026-09-15 13:51:17.793200',0),
(208,'TYPE_CODE_128',10,'2026-09-14 16:00:00.000000',1,'','/images/products/7c9c2bbc-e02d-498f-a08a-053c3b8f6e52.png','["/images/products/7c9c2bbc-e02d-498f-a08a-053c3b8f6e52.png", "/images/products/f2c7787a-c744-4559-8e3a-595f4b33e2b2.png", "/images/products/8a68feb2-99bc-497c-9336-4ce9a28d9482.png"]',1,0,13,0,'Mac Pro',NULL,'AST-260914-0027','BORROW',3,'2026-09-15 10:12:03.393540',0),
(209,'TYPE_CODE_128',3,'2026-09-14 16:00:00.000000',3,NULL,NULL,NULL,3,1,1,0,'Bola Mainan Besar',NULL,'GME-260914-0001','BORROW',35,'2026-09-15 14:38:07.184465',0),
(210,'TYPE_CODE_128',6,'2026-09-14 16:00:00.000000',2,'','/images/products/68a154a4-b168-4a3e-9567-cd0158393540.jpg','["/images/products/68a154a4-b168-4a3e-9567-cd0158393540.jpg", "/images/products/8bbf8438-50c3-463f-a6b6-f2e0df350fc2.jpg"]',2,0,4,0,'Celana Training',NULL,'MHE-260914-0013','REQUEST',3,'2026-09-15 09:59:38.437655',0),
(211,'TYPE_CODE_128',6,'2026-09-14 16:00:00.000000',86,NULL,NULL,NULL,86,1,4,0,'RACER (Lanyard 10, ID Card 39, Stiker 35)',NULL,'MHE-260914-0014','REQUEST',3,'2026-09-15 14:29:19.483031',0),
(212,'TYPE_CODE_128',6,'2026-09-14 16:00:00.000000',82,'','/images/products/bb8b149f-54d1-4996-833e-3ac0a5242105.jpeg','["/images/products/bb8b149f-54d1-4996-833e-3ac0a5242105.jpeg", "/images/products/fe25f2e5-65cc-4140-b348-de14502bfd3d.jpg"]',82,0,4,0,'Tumbler Hitam corpu',NULL,'MHE-260914-0015','REQUEST',3,'2026-09-15 09:46:56.802204',0),
(213,'TYPE_CODE_128',6,'2026-09-14 16:00:00.000000',86,'','/images/products/101be918-85a6-4e8a-b9bc-f5906fc634b1.png','["/images/products/101be918-85a6-4e8a-b9bc-f5906fc634b1.png", "/images/products/fbcd827b-238a-4502-a31e-8c716610ad89.png"]',86,0,4,0,'Buku Hitam Corpu',NULL,'MHE-260914-0016','REQUEST',3,'2026-09-15 10:47:06.018567',0),
(214,'TYPE_CODE_128',6,'2026-09-14 16:00:00.000000',165,'','/images/products/6c14b821-78ed-4ecb-8764-44dc684dd9fb.png','["/images/products/6c14b821-78ed-4ecb-8764-44dc684dd9fb.png", "/images/products/d8d4d244-26f8-4faf-8bbf-f9f662ae506b.png"]',165,0,4,0,'Seminar KIT',NULL,'MHE-260914-0017','REQUEST',3,'2026-09-15 09:34:46.933597',0),
(215,'TYPE_CODE_128',10,'2026-09-14 16:00:00.000000',1,'','/images/products/63836c4c-ebef-4a74-bcac-c01a680b8839.jpeg','["/images/products/63836c4c-ebef-4a74-bcac-c01a680b8839.jpeg", "/images/products/8717060a-155f-44da-b4a5-deb46e12eb2d.jpeg", "/images/products/420e298b-a8a2-466f-8c35-64fb134b70d5.jpg"]',1,0,13,0,'Lenovo Ideapad 3',NULL,'ETK-260914-0001','BORROW',3,'2026-09-15 09:16:28.996001',50),
(216,'TYPE_CODE_128',10,'2026-09-15 10:15:04.130352',3,'','/images/products/8c2c3c7e-fe49-4c1c-b7f6-979f00c6487d.jpg','["/images/products/8c2c3c7e-fe49-4c1c-b7f6-979f00c6487d.jpg"]',3,0,13,0,'Kaset Game Nintendo',NULL,'ASE-260915-0001','BORROW',3,'2026-09-15 10:20:40.964336',0),
(218,'TYPE_CODE_128',10,'2026-09-15 13:50:01.160573',1,NULL,'/images/products/6c231260-f325-4218-804a-5b19aa34709e.jpg','["/images/products/6c231260-f325-4218-804a-5b19aa34709e.jpg", "/images/products/326ad411-9df7-4a7e-8748-3b15e5fe7fec.jpg", "/images/products/492cea05-48e2-4e23-b23d-ef6f04b27506.jpg"]',1,0,12,0,'Camp Coder',NULL,'ASE-260915-0002','BORROW',3,'2026-09-15 13:50:01.160573',0),
(219,'TYPE_CODE_128',6,'2026-09-15 14:21:29.085618',1,NULL,'/images/products/e8978f05-037b-49dd-96f2-c3e0964c953a.png','["/images/products/e8978f05-037b-49dd-96f2-c3e0964c953a.png", "/images/products/5081ea1f-05e5-4006-b1f8-770e54f5a69b.png"]',1,0,13,0,'Jam tangan Guess',NULL,'MHE-260915-0001','REQUEST',3,'2026-09-15 14:21:29.085618',0),
(220,'TYPE_CODE_128',6,'2026-09-15 15:03:56.842249',26,NULL,'/images/products/be93cef5-6c48-478f-b699-db69ddf165db.png','["/images/products/be93cef5-6c48-478f-b699-db69ddf165db.png"]',26,0,4,0,'Buku Buku Malcom Gladwell',NULL,'MHE-260915-0002','REQUEST',3,'2026-09-15 15:03:56.842249',0),
(221,'TYPE_CODE_128',3,'2026-09-15 15:05:09.879065',1,NULL,'/images/products/b2f72384-acbf-4202-8d61-0e761d6817e1.png','["/images/products/b2f72384-acbf-4202-8d61-0e761d6817e1.png"]',1,0,4,0,'Funny Games',NULL,'GME-260915-0002','BORROW',3,'2026-09-15 15:05:09.879065',0),
(222,'TYPE_CODE_128',6,'2026-09-17 11:15:07.780115',9,NULL,'/images/products/99acdf30-8755-4cc6-9c8a-98f97debedc2.jpg','["/images/products/99acdf30-8755-4cc6-9c8a-98f97debedc2.jpg"]',9,0,2,0,'Baju UNTR',NULL,'MHE-260917-0001','REQUEST',3,'2026-09-17 11:15:07.780255',0);
INSERT INTO `product_variants` (`id`,`color`,`created_at`,`image`,`is_hidden`,`product_id`,`size`,`sku`,`stock`,`updated_at`) VALUES
(1,'Putih','2026-09-15 08:00:00.000000','images/products/variants/35f0c68d-7899-4c25-b039-54e54912ff9b.png',0,169,NULL,'MHE-260511-0037-V01',2,'2026-09-15 08:00:00.000000'),
(2,'Biru','2026-09-15 08:00:00.000000','images/products/variants/e809841f-51db-45df-a718-5e8b488ce9c8.png',0,169,NULL,'MHE-260511-0037-V02',2,'2026-09-15 08:00:00.000000'),
(3,'Hijau','2026-09-15 08:00:00.000000','images/products/variants/15465b58-7036-4bd8-8e1e-83b0b8c5bb5a.jpg',0,151,'L','MHE-260511-0014-V01',4,'2026-09-15 08:00:00.000000'),
(4,'Hijau','2026-09-15 08:00:00.000000','images/products/variants/7b47412b-a031-4ee5-ae0d-cb92d673e86c.jpg',0,151,'5XL','MHE-260511-0014-V02',6,'2026-09-15 08:00:00.000000'),
(5,'Hijau','2026-09-15 08:00:00.000000','images/products/variants/ab2b5742-2461-4d67-b89a-c342391dd8cb.jpg',0,151,'M','MHE-260511-0014-V03',1,'2026-09-15 08:00:00.000000'),
(6,'Hitam','2026-09-15 08:00:00.000000','images/products/variants/f17dda97-e562-4438-841e-d7f39327d0b4.png',0,151,'5XL','MHE-260511-0014-V04',5,'2026-09-15 08:00:00.000000'),
(7,'Hitam','2026-09-15 08:00:00.000000','images/products/variants/ab9bf071-2609-4e73-a332-707ed30c6ae3.png',0,151,'XXXL','MHE-260511-0014-V05',5,'2026-09-15 08:00:00.000000'),
(8,'Hijau','2026-09-15 08:00:00.000000','images/products/variants/ae3f6718-5642-436f-b951-25b6254afcb3.jpg',0,151,'4XL','MHE-260511-0014-V06',7,'2026-09-15 08:00:00.000000'),
(9,'Hitam','2026-09-15 08:00:00.000000','images/products/variants/72f89ba7-07e8-447b-9760-3e3276c71f38.png',0,151,'4XL','MHE-260511-0014-V07',14,'2026-09-15 08:00:00.000000'),
(10,'Hijau','2026-09-15 08:00:00.000000','images/products/variants/cac06ae7-2977-4f90-acdb-981964ad8ad9.jpg',0,151,'XXXL','MHE-260511-0014-V08',5,'2026-09-15 08:00:00.000000'),
(11,'Hijau','2026-09-15 08:00:00.000000','images/products/variants/0889bcb7-e7ff-4b3d-a5d7-2521a102b004.jpg',0,151,'XXL','MHE-260511-0014-V09',1,'2026-09-15 08:00:00.000000'),
(12,'Abu-abu','2026-09-15 08:00:00.000000','images/products/variants/de6df9b8-8ea6-4e31-87b4-8ff682604712.jpg',0,151,'XXXL','MHE-260511-0014-V10',10,'2026-09-15 08:00:00.000000'),
(13,'Abu-abu','2026-09-15 08:00:00.000000','images/products/variants/4324d7e1-f0da-4023-8d37-b3809778ae82.jpg',0,151,'4XL','MHE-260511-0014-V11',19,'2026-09-15 08:00:00.000000'),
(14,'Abu-abu','2026-09-15 08:00:00.000000','images/products/variants/c01b0d74-bc42-4b95-8f09-e813771959e4.jpg',0,151,'XXL','MHE-260511-0014-V12',1,'2026-09-15 08:00:00.000000'),
(15,'Abu-abu','2026-09-15 08:00:00.000000','images/products/variants/4005c393-1243-44c1-b9ba-145010c7d867.jpg',0,151,'5XL','MHE-260511-0014-V13',8,'2026-09-15 08:00:00.000000'),
(16,'UNTR','2026-09-15 08:00:00.000000','images/products/variants/30d5ee72-9874-44f9-a912-f34d359084c8.jpg',0,151,'XXL','MHE-260511-0014-V14',5,'2026-09-15 08:00:00.000000'),
(17,'UNTR','2026-09-15 08:00:00.000000','images/products/variants/ebec69f6-8e89-4819-972e-46c73af1cb73.jpg',0,151,'L','MHE-260511-0014-V15',1,'2026-09-15 08:00:00.000000'),
(18,'UNTR','2026-09-15 08:00:00.000000','images/products/variants/88d523f9-b127-4156-b292-86dd79070ae5.jpg',0,151,'M','MHE-260511-0014-V16',1,'2026-09-15 08:00:00.000000'),
(19,'UNTR','2026-09-15 08:00:00.000000','images/products/variants/35539ad3-df9a-4e23-be17-3a837fe287bb.jpg',0,151,'XL','MHE-260511-0014-V17',1,'2026-09-15 08:00:00.000000'),
(20,'Cream','2026-09-15 08:00:00.000000','images/products/variants/5bf9092d-f9bc-41b5-9b92-24c9517081a9.png',0,152,'','MHE-260511-0016-V01',101,'2026-09-15 09:43:34.003700'),
(21,'Hijau','2026-09-15 08:00:00.000000','images/products/variants/8db456a0-d62e-434a-bbdd-410ab9d12f41.png',0,152,'','MHE-260511-0016-V02',92,'2026-09-15 09:43:34.015003'),
(22,'Hijau Turbo','2026-09-15 08:00:00.000000','images/products/variants/4001f257-817c-4b5b-8dc7-60805bd13631.jpg',0,156,'XL','MHE-260511-0021-V01',1,'2026-09-15 08:00:00.000000'),
(23,'Abu UT Fresh','2026-09-15 08:00:00.000000','images/products/variants/a0fc7ef4-5fbb-4792-9378-5dececa205ab.jpg',0,156,'XXL','MHE-260511-0021-V02',7,'2026-09-15 08:00:00.000000'),
(24,'Abu UT Fresh','2026-09-15 08:00:00.000000','images/products/variants/96f0e7c0-0fe7-488e-9186-cfaa2ffb71e2.jpg',0,156,'XXXL','MHE-260511-0021-V03',3,'2026-09-15 08:00:00.000000'),
(25,'Abu UT Fresh','2026-09-15 08:00:00.000000','images/products/variants/32d62b06-b27f-4902-9541-500465b05f68.jpg',0,156,'XL','MHE-260511-0021-V04',22,'2026-09-15 08:00:00.000000'),
(26,'Abu UT Fresh','2026-09-15 08:00:00.000000','images/products/variants/e30da4bc-7f33-4217-997c-7160d5f281cb.jpg',0,156,'4XL','MHE-260511-0021-V05',3,'2026-09-15 08:00:00.000000'),
(27,'Abu UT Fresh','2026-09-15 08:00:00.000000','images/products/variants/96f0e7c0-0fe7-488e-9186-cfaa2ffb71e2.jpg',0,156,'3XL','MHE-260511-0021-V06',5,'2026-09-15 08:00:00.000000'),
(28,'Abu UT Fresh','2026-09-15 08:00:00.000000','images/products/variants/066185df-2fc2-4338-8b78-e242cc5da4cc.jpg',0,156,'M','MHE-260511-0021-V07',0,'2026-09-15 08:00:00.000000'),
(29,'Abu UT Fresh','2026-09-15 08:00:00.000000','images/products/variants/a0fc7ef4-5fbb-4792-9378-5dececa205ab.jpg',0,156,'S','MHE-260511-0021-V08',6,'2026-09-15 08:00:00.000000'),
(30,'Abu UT Fresh','2026-09-15 08:00:00.000000','images/products/variants/15e01563-1e33-4202-b626-907c16da7b7f.jpg',0,156,'L','MHE-260511-0021-V09',23,'2026-09-15 08:00:00.000000'),
(31,'Hitam UT Fresh','2026-09-15 08:00:00.000000','images/products/variants/323d8147-7c74-4a30-8ef6-1193e472a0fc.jpg',0,156,'3XL','MHE-260511-0021-V10',3,'2026-09-15 08:00:00.000000'),
(32,'Hitam UT Fresh','2026-09-15 08:00:00.000000','images/products/variants/8d7f4345-a606-4e07-b0bc-d84cf035ebe8.jpg',0,156,'XL','MHE-260511-0021-V11',34,'2026-09-15 08:00:00.000000'),
(33,'Hitam UT Fresh','2026-09-15 08:00:00.000000','images/products/variants/9246f42f-f70c-44a0-a3ea-e625677873bb.jpg',0,156,'XXL','MHE-260511-0021-V12',21,'2026-09-15 08:00:00.000000'),
(34,'Hitam UT Fresh','2026-09-15 08:00:00.000000','images/products/variants/4e3ac626-6f95-4dbd-aeeb-31fe6f326edb.jpg',0,156,'L','MHE-260511-0021-V13',40,'2026-09-15 08:00:00.000000'),
(35,'Hitam UT Fresh','2026-09-15 08:00:00.000000','images/products/variants/a1a60670-6086-43c7-9fac-2becfe45fc62.jpg',0,156,'S','MHE-260511-0021-V14',10,'2026-09-15 08:00:00.000000'),
(36,'Hijau Turbo','2026-09-15 08:00:00.000000','images/products/variants/4001f257-817c-4b5b-8dc7-60805bd13631.jpg',0,156,NULL,'MHE-260511-0021-V15',2,'2026-09-15 08:00:00.000000'),
(37,'Pink plastik set','2026-09-15 08:00:00.000000','images/products/variants/4f7f9ada-6ea6-4d42-be55-b461899a2781.png',0,157,'','MHE-260511-0022-V01',46,'2026-09-15 15:19:17.525785'),
(38,'Ungu plastik set','2026-09-15 08:00:00.000000','images/products/variants/9c3dc6df-bf70-460c-81a1-1fae3b384fd0.png',0,157,'','MHE-260511-0022-V02',49,'2026-09-15 15:19:17.532228'),
(39,'Hijau plastik set','2026-09-15 08:00:00.000000','images/products/variants/2be58a22-838a-4eb1-a82a-931f1c207682.png',0,157,'','MHE-260511-0022-V03',36,'2026-09-15 15:19:17.542652'),
(40,'Coklat plastik set','2026-09-15 08:00:00.000000','images/products/variants/cd3c45d2-d470-4804-b267-ae15463a9b4c.png',0,157,'','MHE-260511-0022-V04',55,'2026-09-15 15:19:17.552259'),
(41,'MERAH SET PLATSIK','2026-09-15 08:00:00.000000','images/products/variants/02c68456-3c5d-4e92-89a4-709a3de4e134.png',0,157,'','MHE-260511-0022-V15',37,'2026-09-15 15:19:17.558204'),
(42,'BIRU SET PLASTIK','2026-09-15 08:00:00.000000','images/products/variants/de3b5836-abc4-45bf-a807-d6bb260589b2.png',0,157,'','MHE-260511-0022-V16',60,'2026-09-15 15:19:17.566030'),
(43,'Besi Tali Coklat','2026-09-15 08:00:00.000000','images/products/variants/d5022841-a5c9-439e-a3d3-509738818624.png',0,158,'','MHE-260511-0023-V01',71,'2026-09-17 11:08:28.177859'),
(44,'Besi Tali Kuning','2026-09-15 08:00:00.000000','images/products/variants/f4259df0-e414-4dc8-b487-6b398d9da6e4.png',0,158,'','MHE-260511-0023-V02',53,'2026-09-17 11:08:28.177932'),
(45,'Hitam Polos','2026-09-15 08:00:00.000000','images/products/variants/48a6f583-546e-4071-9455-e31031e96114.png',0,159,'','MHE-260511-0024-V01',53,'2026-09-15 15:11:32.705033'),
(46,'HITAM  UT Smart','2026-09-15 08:00:00.000000','images/products/variants/fa0c0ca4-1868-4739-a111-a51dfa284766.png',0,159,'','MHE-260511-0024-V02',245,'2026-09-15 15:11:32.705047'),
(47,'HIJAU DAUN  UT Smart','2026-09-15 08:00:00.000000','images/products/variants/9256f670-f2b8-495f-8fea-08b966f8791e.png',0,159,'','MHE-260511-0024-V03',83,'2026-09-15 15:11:32.705048'),
(48,'HIJAU ELANG  UT Smart','2026-09-15 08:00:00.000000','images/products/variants/02ae0f51-36f8-41dd-ae5b-3ab572a4fd2a.png',0,159,'','MHE-260511-0024-V04',77,'2026-09-15 15:11:32.705050'),
(49,'BATIK COKLAT  CINTA BUDAYA','2026-09-15 08:00:00.000000','images/products/variants/c06b1758-3eaf-4156-8e7c-7c85a5d750c0.png',0,159,'','MHE-260511-0024-V05',72,'2026-09-15 15:11:32.705052'),
(50,'BATIK MERAH  CINTA BUDAYA','2026-09-15 08:00:00.000000','images/products/variants/272da281-df9e-4b4a-9231-76a2d96e4de8.png',0,159,'','MHE-260511-0024-V06',25,'2026-09-15 15:11:32.705054');
INSERT INTO `product_variants` (`id`,`color`,`created_at`,`image`,`is_hidden`,`product_id`,`size`,`sku`,`stock`,`updated_at`) VALUES
(51,'MERAH  SMART PEOPLE','2026-09-15 08:00:00.000000','images/products/variants/39b01313-3feb-4de7-9177-a8e683765ab6.png',0,159,'','MHE-260511-0024-V07',145,'2026-09-15 15:11:32.714447'),
(52,'MERAH  UT SMART','2026-09-15 08:00:00.000000','images/products/variants/9cc8e384-ddaf-4965-ab96-670f501019ce.png',0,159,'','MHE-260511-0024-V08',31,'2026-09-15 15:11:32.726718'),
(53,'KUNING  UT SMART','2026-09-15 08:00:00.000000','images/products/variants/c8610b72-93e2-48e3-b316-b3b13cfe4816.png',0,159,'','MHE-260511-0024-V09',62,'2026-09-15 15:11:32.727316'),
(54,'BIRU MUDA  UT SMART','2026-09-15 08:00:00.000000','images/products/variants/e170ba1f-f3c5-4ebe-89c9-2e7041dcfb96.png',0,159,'','MHE-260511-0024-V10',104,'2026-09-15 15:11:32.727318'),
(55,'Putih','2026-09-15 08:00:00.000000','images/products/variants/e4112273-69cb-4d1b-851d-171391f666f2.png',0,162,NULL,'MHE-260511-0032-V01',10,'2026-09-15 08:00:00.000000'),
(56,'Black','2026-09-15 08:00:00.000000','images/products/variants/261669bf-68c7-4e2a-9129-c646e65b2ced.png',0,162,NULL,'MHE-260511-0032-V02',10,'2026-09-15 08:00:00.000000'),
(57,'Hitam Polos','2026-09-15 08:00:00.000000',NULL,0,80,NULL,'FCY-260511-0023-V01',4,'2026-09-15 08:00:00.000000'),
(58,'Best Photo','2026-09-15 08:00:00.000000',NULL,0,80,NULL,'FCY-260511-0023-V02',1,'2026-09-15 08:00:00.000000'),
(59,'','2026-09-15 08:00:00.000000','images/products/variants/6296bd5c-1396-437d-9bab-9eec5bcdbb17.jpg',0,135,NULL,'FCY-260511-0049-V01',2,'2026-09-15 08:00:00.000000'),
(60,'warna warni','2026-09-15 08:00:00.000000','images/products/variants/13b3ad3e-ddc1-4e53-97c8-ae2186f96545.jpg',0,135,NULL,'FCY-260511-0049-V02',14,'2026-09-15 08:00:00.000000'),
(61,'bening','2026-09-15 08:00:00.000000','images/products/variants/1d58b7c7-7322-4f40-8a7f-f959d00e780b.jpg',0,135,NULL,'FCY-260511-0049-V03',53,'2026-09-15 08:00:00.000000'),
(62,'Plastik Polkadot','2026-09-15 08:00:00.000000','images/products/variants/70340447-73a6-49a9-a0d6-39d8d9142095.jpg',0,136,NULL,'FCY-260511-0050-V01',20,'2026-09-15 08:00:00.000000'),
(63,'Kertas Warna','2026-09-15 08:00:00.000000','images/products/variants/4a412775-004e-407c-baa0-e1c0596f1059.jpg',0,136,NULL,'FCY-260511-0050-V02',78,'2026-09-15 08:00:00.000000'),
(64,'jahit','2026-09-15 08:00:00.000000','images/products/variants/7e5b21dc-67d3-4e98-ba54-58f85940ef59.jpg',0,137,NULL,'FCY-260511-0051-V01',5,'2026-09-15 08:00:00.000000'),
(65,'kasur','2026-09-15 08:00:00.000000',NULL,0,137,NULL,'FCY-260511-0051-V02',6,'2026-09-15 08:00:00.000000'),
(66,'tosca','2026-09-15 08:00:00.000000',NULL,0,140,NULL,'FCY-260511-0054-V01',1,'2026-09-15 08:00:00.000000'),
(67,'putih','2026-09-15 08:00:00.000000',NULL,0,140,NULL,'FCY-260511-0054-V02',2,'2026-09-15 08:00:00.000000'),
(68,'merah','2026-09-15 08:00:00.000000',NULL,0,140,NULL,'FCY-260511-0054-V03',1,'2026-09-15 08:00:00.000000'),
(69,'hitam coklat','2026-09-15 08:00:00.000000',NULL,0,140,NULL,'FCY-260511-0054-V04',1,'2026-09-15 08:00:00.000000'),
(70,'Warna Hitam','2026-09-15 08:00:00.000000','images/products/variants/8b799d4c-c8a3-40c7-9882-4fa8b17ab73d.png',0,134,NULL,'MHE-260511-0007-V01',30,'2026-09-15 08:00:00.000000'),
(71,'Warna Biru','2026-09-15 08:00:00.000000','images/products/variants/3d078a7a-755d-4c0a-98ed-bfd49b7aec7c.png',0,134,NULL,'MHE-260511-0007-V02',106,'2026-09-15 08:00:00.000000'),
(72,'Warna Kuning','2026-09-15 08:00:00.000000','images/products/variants/797111df-6349-4a7e-917f-e9e18362bbb2.png',0,134,NULL,'MHE-260511-0007-V03',60,'2026-09-15 08:00:00.000000'),
(73,'Warna Pink','2026-09-15 08:00:00.000000','images/products/variants/f2503286-2499-4a3c-8774-cce9a791ef0d.png',0,134,NULL,'MHE-260511-0007-V04',83,'2026-09-15 08:00:00.000000'),
(74,'Hitam','2026-09-15 08:00:00.000000','images/products/variants/5bc9c15e-5809-4ef3-8a59-7607c61ac8cb.jpg',0,168,'','MHE-260511-0036-V02',0,'2026-09-15 09:40:56.772544'),
(75,'Solution PSDH','2026-09-15 08:00:00.000000','images/products/variants/74565b97-9fa9-4f1b-9633-493dd0d999b0.jpg',0,168,'M','MHE-260511-0036-V03',1,'2026-09-15 09:40:56.772572'),
(76,'Solution PSDH','2026-09-15 08:00:00.000000','images/products/variants/6775cbeb-34ca-4d4f-af36-990f7e40d7d9.jpg',0,168,'L','MHE-260511-0036-V04',3,'2026-09-15 09:40:56.772576'),
(77,'Solution PSDH','2026-09-15 08:00:00.000000','images/products/variants/f58b11a5-bf0e-48f6-b6fc-9ee764627881.jpg',0,168,'XL','MHE-260511-0036-V05',1,'2026-09-15 09:40:56.772781'),
(78,'Corpu Putih','2026-09-15 08:00:00.000000','images/products/variants/cee7a0d9-7593-4c37-8287-bbcd133852bd.png',0,168,'M','MHE-260511-0036-V06',1,'2026-09-15 09:40:56.772856'),
(79,'Corpu Putih','2026-09-15 08:00:00.000000','images/products/variants/84ce9997-7a9e-4917-9078-73df5644e69b.png',0,168,'XXL','MHE-260511-0036-V07',5,'2026-09-15 09:40:56.772861'),
(82,'Default','2026-09-15 08:00:00.000000',NULL,0,166,NULL,'MHE-260511-0033-V01',0,'2026-09-15 08:00:00.000000'),
(83,'UNTR Lis Kuning','2026-09-15 08:00:00.000000',NULL,0,166,'L','MHE-260511-0033-V02',2,'2026-09-15 08:00:00.000000'),
(84,'UNTR Lis Kuning','2026-09-15 08:00:00.000000',NULL,0,166,'All Size','MHE-260511-0033-V03',105,'2026-09-15 08:00:00.000000'),
(85,'Navy Mekanik','2026-09-15 08:00:00.000000',NULL,0,166,'S','MHE-260511-0033-V04',4,'2026-09-15 08:00:00.000000'),
(86,'Navy Mekanik','2026-09-15 08:00:00.000000',NULL,0,166,'M','MHE-260511-0033-V05',7,'2026-09-15 08:00:00.000000'),
(87,'Navy Mekanik','2026-09-15 08:00:00.000000',NULL,0,166,'4XL','MHE-260511-0033-V06',1,'2026-09-15 08:00:00.000000'),
(88,'Navy Fasilitator','2026-09-15 08:00:00.000000',NULL,0,166,'3XL','MHE-260511-0033-V07',1,'2026-09-15 08:00:00.000000'),
(89,'Navy Consultan','2026-09-15 08:00:00.000000',NULL,0,166,'S','MHE-260511-0033-V08',1,'2026-09-15 08:00:00.000000'),
(90,'Navy Consultan','2026-09-15 08:00:00.000000',NULL,0,166,'M','MHE-260511-0033-V09',2,'2026-09-15 08:00:00.000000'),
(91,'Navy Consultan','2026-09-15 08:00:00.000000',NULL,0,166,'L','MHE-260511-0033-V10',8,'2026-09-15 08:00:00.000000'),
(92,'Navy Consultan','2026-09-15 08:00:00.000000',NULL,0,166,'All Size','MHE-260511-0033-V11',1,'2026-09-15 08:00:00.000000'),
(93,'Navy Consultan','2026-09-15 08:00:00.000000',NULL,0,166,'4XL','MHE-260511-0033-V12',1,'2026-09-15 08:00:00.000000'),
(94,'Navy Consultan','2026-09-15 08:00:00.000000',NULL,0,166,'XXL','MHE-260511-0033-V13',1,'2026-09-15 08:00:00.000000'),
(95,'Hitam (PU) Lengan Pendek','2026-09-15 08:00:00.000000','images/products/variants/434f0743-0cad-4947-b76a-0b351f9d12b1.jpg',0,167,'M','MHE-260511-0035-V01',6,'2026-09-15 08:00:00.000000'),
(96,'Hitam (PU) Lengan Pendek','2026-09-15 08:00:00.000000','images/products/variants/048e4693-ae17-477b-862b-d66948cefc1f.jpg',0,167,'L','MHE-260511-0035-V02',40,'2026-09-15 08:00:00.000000'),
(97,'Hitam (PU) Lengan Pendek','2026-09-15 08:00:00.000000','images/products/variants/b8f5e624-6f54-43b5-973a-bf50e3d5f978.jpg',0,167,'XL','MHE-260511-0035-V03',20,'2026-09-15 08:00:00.000000'),
(98,'Hitam (PU) Lengan Pendek','2026-09-15 08:00:00.000000','images/products/variants/b0529619-0d3c-4d11-9250-49ddc135c6b7.jpg',0,167,'XXL','MHE-260511-0035-V04',3,'2026-09-15 08:00:00.000000'),
(99,'Hitam (PU) Lengan Pendek','2026-09-15 08:00:00.000000','images/products/variants/97e65a8d-e937-48ba-ae82-0872b9f502e8.jpg',0,167,'3XL','MHE-260511-0035-V05',1,'2026-09-15 08:00:00.000000'),
(100,'Hitam (PU) Lengan Pendek','2026-09-15 08:00:00.000000','images/products/variants/48988b32-2608-470d-baee-c9758a563ed5.jpg',0,167,'4XL','MHE-260511-0035-V06',2,'2026-09-15 08:00:00.000000'),
(101,'Hitam (PU) Lengan Pendek','2026-09-15 08:00:00.000000','images/products/variants/82f5dacb-137f-4f74-aec2-73db0cbc915e.jpg',0,167,'5XL','MHE-260511-0035-V07',2,'2026-09-15 08:00:00.000000'),
(102,'','2026-09-15 09:32:48.195966',NULL,0,210,'2XL','MHE-260914-0013-V01',1,'2026-09-15 09:59:38.461920');
INSERT INTO `product_variants` (`id`,`color`,`created_at`,`image`,`is_hidden`,`product_id`,`size`,`sku`,`stock`,`updated_at`) VALUES
(103,'','2026-09-15 09:32:48.198055',NULL,0,210,'3XL','MHE-260914-0013-V02',1,'2026-09-15 09:59:38.464494'),
(104,'What the Dog Saw','2026-09-15 15:03:56.875750','images/products/variants/10fc97eb-a2d9-4b9e-a31b-fd43ff1b8bb1.png',0,220,'','MHE-260915-0002-V01',26,'2026-09-15 15:03:56.875858'),
(105,'David and Goliath','2026-09-15 15:03:56.887463','images/products/variants/70bdadc6-514f-43ab-b679-b6b66561df45.png',0,220,'','MHE-260915-0002-V02',26,'2026-09-15 15:03:56.887463'),
(106,'Outliers','2026-09-15 15:03:56.903669','images/products/variants/5eefec78-9d33-408e-befc-134ff20664f0.png',0,220,'','MHE-260915-0002-V03',26,'2026-09-15 15:03:56.903669'),
(107,'Kremlin School','2026-09-15 15:03:56.920775','images/products/variants/7425f2a2-c50e-4480-b432-8dc29069cb54.png',0,220,'','MHE-260915-0002-V04',10,'2026-09-15 15:03:56.920775'),
(108,'Blink','2026-09-15 15:03:56.934118','images/products/variants/31a3c9c4-e4e4-4799-bb6e-157f41182cc8.png',0,220,'','MHE-260915-0002-V05',26,'2026-09-15 15:03:56.934118'),
(109,'ID Card UT Smart (Besi) Kuning biasa','2026-09-15 16:55:53.902948','images/products/variants/2b9290e2-ed1e-486b-96a5-adf56499196b.png',0,158,'','MHE-260511-0023-V03',40,'2026-09-17 11:08:28.177944'),
(110,'Besi Tali Hitam','2026-09-15 16:55:53.911864','images/products/variants/1acd103d-cf2b-490d-9622-5feecfe93860.png',0,158,'','MHE-260511-0023-V04',154,'2026-09-17 11:08:28.177964'),
(111,'Besi Tali Hijau','2026-09-15 16:55:53.921217','images/products/variants/8f7f1f9d-63a5-4829-a098-78fa3e2db059.png',0,158,'','MHE-260511-0023-V05',70,'2026-09-17 11:08:28.177971'),
(112,'Besi Merah terang','2026-09-15 16:55:53.933201','images/products/variants/aeb5c728-3b0a-4d76-9046-114b78720b09.png',0,158,'','MHE-260511-0023-V06',133,'2026-09-17 11:08:28.177978'),
(113,'Besi Biru Muda ','2026-09-17 11:06:41.221582','images/products/variants/3379ff12-9053-477d-83f5-857533262a2d.png',0,158,'','MHE-260511-0023-V07',110,'2026-09-17 11:08:28.197537'),
(114,'Racer','2026-09-17 11:08:28.211538','images/products/variants/baa68b88-c598-49b0-b763-8012da570079.png',0,158,'','MHE-260511-0023-V08',10,'2026-09-17 11:08:28.211539'),
(115,'Kaos Hitam','2026-09-17 11:15:07.873102','images/products/variants/558983fa-b7c5-411d-9c03-d38b8184eedc.jpg',0,222,'L','MHE-260917-0001-V01',4,'2026-09-17 11:15:07.873102'),
(116,'Kaos Hitam','2026-09-17 11:15:07.883678','images/products/variants/a4fc216c-8982-45f2-9504-4ab597740447.jpg',0,222,'XL','MHE-260917-0001-V02',3,'2026-09-17 11:15:07.883678'),
(117,'Polo Hitam','2026-09-17 11:15:07.892571','images/products/variants/8a989f6d-d2f3-4266-92f2-00f6a1cfee81.jpg',0,222,'L','MHE-260917-0001-V03',1,'2026-09-17 11:15:07.892571'),
(118,'Polo Hitam','2026-09-17 11:15:07.902889','images/products/variants/f4100226-195f-4069-b268-bde11ceb392f.jpg',0,222,'XL','MHE-260917-0001-V04',2,'2026-09-17 11:15:07.902889');

ALTER TABLE `categories` AUTO_INCREMENT=11;
ALTER TABLE `divisions` AUTO_INCREMENT=15;
ALTER TABLE `locations` AUTO_INCREMENT=15;
ALTER TABLE `units` AUTO_INCREMENT=36;
ALTER TABLE `users` AUTO_INCREMENT=7;
ALTER TABLE `products` AUTO_INCREMENT=223;
ALTER TABLE `product_variants` AUTO_INCREMENT=119;

SET FOREIGN_KEY_CHECKS=1;
