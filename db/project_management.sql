-- phpMyAdmin SQL Dump
-- version 5.2.1
-- https://www.phpmyadmin.net/
--
-- Host: 127.0.0.1
-- Generation Time: Nov 29, 2026 at 10:40 PM
-- Server version: 10.4.32-MariaDB
-- PHP Version: 8.2.12

SET SQL_MODE = "NO_AUTO_VALUE_ON_ZERO";
START TRANSACTION;
SET time_zone = "+00:00";


/*!40101 SET @OLD_CHARACTER_SET_CLIENT=@@CHARACTER_SET_CLIENT */;
/*!40101 SET @OLD_CHARACTER_SET_RESULTS=@@CHARACTER_SET_RESULTS */;
/*!40101 SET @OLD_COLLATION_CONNECTION=@@COLLATION_CONNECTION */;
/*!40101 SET NAMES utf8mb4 */;

--
-- Database: `project_management`
--

-- --------------------------------------------------------

--
-- Table structure for table `auth_sessions`
--

CREATE TABLE `auth_sessions` (
  `session_id` binary(16) NOT NULL,
  `employee_id` int(11) NOT NULL,
  `created_at` datetime(6) NOT NULL,
  `expires_at` datetime(6) NOT NULL,
  `revoked_at` datetime(6) DEFAULT NULL
) ;

-- --------------------------------------------------------

--
-- Table structure for table `currencies`
--

CREATE TABLE `currencies` (
  `currency_code` char(3) NOT NULL,
  `currency_name` varchar(100) NOT NULL,
  `is_active` tinyint(1) NOT NULL DEFAULT 1,
  `created_at` datetime(6) NOT NULL DEFAULT current_timestamp(6),
  `updated_at` datetime(6) NOT NULL DEFAULT current_timestamp(6) ON UPDATE current_timestamp(6)
) ;

--
-- Dumping data for table `currencies`
--

INSERT INTO `currencies` (`currency_code`, `currency_name`, `is_active`, `created_at`, `updated_at`) VALUES
('BDT', 'Bangladeshi Taka', 1, '2026-11-22 23:20:19.417686', '2026-11-22 23:20:19.417686'),
('EUR', 'Euro', 1, '2026-11-22 23:20:19.417686', '2026-11-22 23:20:19.417686'),
('GBP', 'Pound Sterling', 1, '2026-11-22 23:20:19.417686', '2026-11-22 23:20:19.417686'),
('JPY', 'Japanese Yen', 1, '2026-11-22 23:20:19.417686', '2026-11-22 23:20:19.417686'),
('USD', 'US Dollar', 1, '2026-11-22 23:20:19.417686', '2026-11-22 23:20:19.417686');

-- --------------------------------------------------------

--
-- Table structure for table `employees`
--

CREATE TABLE `employees` (
  `employee_id` int(11) NOT NULL,
  `first_name` varchar(255) NOT NULL,
  `last_name` varchar(255) NOT NULL,
  `email` varchar(320) NOT NULL,
  `job_title` varchar(25) NOT NULL,
  `business_phone` varchar(15) DEFAULT NULL,
  `home_phone` varchar(15) DEFAULT NULL,
  `mobile_phone` varchar(15) DEFAULT NULL,
  `address` text DEFAULT NULL,
  `city` varchar(50) DEFAULT NULL,
  `state/province` varchar(50) DEFAULT NULL,
  `zip/postal_code` varchar(10) DEFAULT NULL,
  `country/region` varchar(50) DEFAULT NULL,
  `notes` text DEFAULT NULL,
  `username` varchar(255) NOT NULL,
  `password_hash` longtext NOT NULL,
  `role` varchar(32) NOT NULL DEFAULT 'Employee',
  `is_enabled` tinyint(1) NOT NULL DEFAULT 1,
  `failed_login_attempts` int(10) UNSIGNED NOT NULL DEFAULT 0,
  `lockout_end_time` datetime(6) DEFAULT NULL,
  `email_verified_at` datetime(6) DEFAULT NULL
) ;

--
-- Dumping data for table `employees`
--

INSERT INTO `employees` (`employee_id`, `first_name`, `last_name`, `email`, `job_title`, `business_phone`, `home_phone`, `mobile_phone`, `address`, `city`, `state/province`, `zip/postal_code`, `country/region`, `notes`, `username`, `password_hash`, `role`, `is_enabled`, `failed_login_attempts`, `lockout_end_time`, `email_verified_at`) VALUES
(0, 'System', 'Administrator', 'admin@project.com', 'Administrator', '01710000000', NULL, '01710000000', 'Admin Office', 'Dhaka', 'Dhaka', '1000', 'Bangladesh', 'System administrator account', 'admin', '$2y$10$92IXUNpkjO0rOQ5byMi.Ye4oKoEa3Ro9llC/.og/at2uheWG/igi.', 'Administrator', 1, 89, '2026-11-28 11:20:09.049297', NULL),
(1, 'John', 'Smith', 'john.smith@project.com', 'Project Manager', '01710000001', NULL, '01710000001', 'House 12, Road 5', 'Dhaka', 'Dhaka', '1205', 'Bangladesh', 'Senior project manager', 'john.smith', '$2y$10$92IXUNpkjO0rOQ5byMi.Ye4oKoEa3Ro9llC/.og/at2uheWG/igi.', 'Employee', 1, 14, '2026-11-23 08:49:15.518385', NULL),
(2, 'Sarah', 'Johnson', 'sarah.johnson@project.com', 'Developer', '01710000002', NULL, '01710000002', 'House 15, Road 8', 'Dhaka', 'Dhaka', '1212', 'Bangladesh', 'Backend developer', 'sarah.johnson', '$2y$10$92IXUNpkjO0rOQ5byMi.Ye4oKoEa3Ro9llC/.og/at2uheWG/igi.', 'Employee', 1, 0, NULL, NULL),
(3, 'Michael', 'Brown', 'michael.brown@project.com', 'Designer', '01710000003', NULL, '01710000003', 'House 20, Road 3', 'Chattogram', 'Chattogram', '4000', 'Bangladesh', 'UI/UX designer', 'michael.brown', '$2y$10$92IXUNpkjO0rOQ5byMi.Ye4oKoEa3Ro9llC/.og/at2uheWG/igi.', 'Employee', 1, 9, '2026-11-23 06:30:46.894932', NULL),
(4, 'Emily', 'Davis', 'emily.davis@project.com', 'Developer', '01710000004', NULL, '01710000004', 'House 25, Road 2', 'Dhaka', 'Dhaka', '1215', 'Bangladesh', 'Frontend developer', 'emily.davis', '$2y$10$92IXUNpkjO0rOQ5byMi.Ye4oKoEa3Ro9llC/.og/at2uheWG/igi.', 'Employee', 1, 0, NULL, NULL),
(5, 'David', 'Wilson', 'david.wilson@project.com', 'QA Engineer', '01710000005', NULL, '01710000005', 'House 30, Road 7', 'Sylhet', 'Sylhet', '3100', 'Bangladesh', 'Software quality assurance', 'david.wilson', '$2y$10$92IXUNpkjO0rOQ5byMi.Ye4oKoEa3Ro9llC/.og/at2uheWG/igi.', 'Employee', 1, 0, NULL, NULL),
(6, 'Jessica', 'Taylor', 'jessica.taylor@project.com', 'Business Analyst', '01710000006', NULL, '01710000006', 'House 35, Road 4', 'Dhaka', 'Dhaka', '1229', 'Bangladesh', 'Business analyst', 'jessica.taylor', '$2y$10$92IXUNpkjO0rOQ5byMi.Ye4oKoEa3Ro9llC/.og/at2uheWG/igi.', 'Employee', 1, 0, NULL, NULL),
(7, 'Robert', 'Anderson', 'robert.anderson@project.com', 'Developer', '01710000007', NULL, '01710000007', 'House 40, Road 6', 'Rajshahi', 'Rajshahi', '6000', 'Bangladesh', 'Full stack developer', 'robert.anderson', '$2y$10$92IXUNpkjO0rOQ5byMi.Ye4oKoEa3Ro9llC/.og/at2uheWG/igi.', 'Employee', 1, 0, NULL, NULL),
(8, 'Linda', 'Thomas', 'linda.thomas@project.com', 'Project Manager', '01710000008', NULL, '01710000008', 'House 45, Road 9', 'Dhaka', 'Dhaka', '1207', 'Bangladesh', 'Project coordinator', 'linda.thomas', '$2y$10$92IXUNpkjO0rOQ5byMi.Ye4oKoEa3Ro9llC/.og/at2uheWG/igi.', 'Employee', 1, 0, NULL, NULL),
(9, 'James', 'Martin', 'james.martin@project.com', 'Developer', '01710000009', NULL, '01710000009', 'House 50, Road 10', 'Khulna', 'Khulna', '9100', 'Bangladesh', 'Database developer', 'james.martin', '$2y$10$92IXUNpkjO0rOQ5byMi.Ye4o3Ro9llC/.og/at2uheWG/igi.', 'Employee', 1, 0, NULL, NULL),
(10, 'Muhammad Sultan', 'Al Mahfuz', 'mahfuz225bd@gmail.com', 'Programmer', '123', NULL, '456', NULL, 'Dhaka', NULL, NULL, NULL, 'Something...', 'mahfuz', '!credentials-not-configured:fc64a24a38d546808003a2ebb4954264', 'Employee', 0, 0, NULL, NULL);

-- --------------------------------------------------------

--
-- Table structure for table `password_reset_tokens`
--

CREATE TABLE `password_reset_tokens` (
  `token_hash` binary(32) NOT NULL,
  `employee_id` int(11) NOT NULL,
  `created_at` datetime(6) NOT NULL,
  `expires_at` datetime(6) NOT NULL,
  `consumed_at` datetime(6) DEFAULT NULL
) ;

-- --------------------------------------------------------

--
-- Table structure for table `projects`
--

CREATE TABLE `projects` (
  `project_id` int(11) NOT NULL,
  `project_name` varchar(255) NOT NULL,
  `priority` int(11) DEFAULT NULL,
  `status` int(11) DEFAULT NULL,
  `begin_date` date DEFAULT NULL,
  `end_date` date DEFAULT NULL,
  `budget_in_days` decimal(15,2) DEFAULT NULL,
  `budget` decimal(15,2) DEFAULT NULL,
  `notes` text DEFAULT NULL,
  `employee_id` int(11) DEFAULT NULL,
  `category_id` int(11) DEFAULT NULL,
  `percentage_of_completion` decimal(5,2) NOT NULL DEFAULT 0.00,
  `location` varchar(500) DEFAULT NULL,
  `currency_code` char(3) DEFAULT NULL,
  `is_archived` tinyint(1) NOT NULL DEFAULT 0,
  `archived_at` datetime(6) DEFAULT NULL,
  `archived_by_employee_id` int(11) DEFAULT NULL,
  `record_version` bigint(20) UNSIGNED NOT NULL DEFAULT 1
) ;

--
-- Dumping data for table `projects`
--

INSERT INTO `projects` (`project_id`, `project_name`, `priority`, `status`, `begin_date`, `end_date`, `budget_in_days`, `budget`, `notes`, `employee_id`, `category_id`, `percentage_of_completion`, `location`, `currency_code`, `is_archived`, `archived_at`, `archived_by_employee_id`, `record_version`) VALUES
(1, 'Project Management System', 1, 2, '2026-01-01', '2026-12-31', 180.00, 500000.00, 'Development of an enterprise project management system', 1, NULL, 0.00, NULL, NULL, 0, NULL, NULL, 1),
(2, 'E-Commerce Platform', 2, 2, '2026-02-01', '2026-10-31', 150.00, 750000.00, 'Online shopping platform development', 8, NULL, 46.36, NULL, NULL, 0, NULL, NULL, 4),
(3, 'Mobile Banking Application', 1, 3, '2026-03-01', '2026-11-30', 200.00, 1200000.00, 'Secure mobile banking application', 1, NULL, 0.00, NULL, NULL, 0, NULL, NULL, 1),
(4, 'Company Website Redesign', 3, 2, '2026-04-01', '2026-08-31', 90.00, 250000.00, 'Corporate website redesign and optimization', 8, NULL, 0.00, NULL, NULL, 1, '2026-11-29 21:15:52.693798', 0, 2),
(5, 'Inventory Management System', 2, 1, '2026-05-01', '2027-01-31', 160.00, 600000.00, 'Inventory and warehouse management software', 1, NULL, 6.45, NULL, NULL, 0, NULL, NULL, 7),
(6, 'Project A', 2, 2, '2026-11-30', '2026-11-30', 10.00, 200.00, 'Something', 1, 1, 0.00, 'Dhaka', 'BDT', 0, NULL, NULL, 6);

-- --------------------------------------------------------

--
-- Table structure for table `project_categories`
--

CREATE TABLE `project_categories` (
  `category_id` int(11) NOT NULL,
  `category_name` varchar(255) NOT NULL,
  `is_active` tinyint(1) NOT NULL DEFAULT 1,
  `created_at` datetime(6) NOT NULL DEFAULT current_timestamp(6),
  `updated_at` datetime(6) NOT NULL DEFAULT current_timestamp(6) ON UPDATE current_timestamp(6)
) ENGINE=InnoDB DEFAULT CHARSET=utf8mb4 COLLATE=utf8mb4_unicode_ci;

--
-- Dumping data for table `project_categories`
--

INSERT INTO `project_categories` (`category_id`, `category_name`, `is_active`, `created_at`, `updated_at`) VALUES
(1, 'General', 1, '2026-11-22 23:20:19.371452', '2026-11-22 23:20:19.371452');

-- --------------------------------------------------------

--
-- Table structure for table `project_task_audit_events`
--

CREATE TABLE `project_task_audit_events` (
  `audit_event_id` bigint(20) UNSIGNED NOT NULL,
  `occurred_at` datetime(6) NOT NULL DEFAULT current_timestamp(6),
  `actor_employee_id` int(11) DEFAULT NULL,
  `actor_display_name` varchar(255) DEFAULT NULL,
  `action_name` varchar(100) NOT NULL,
  `target_type` varchar(32) NOT NULL,
  `target_id` int(11) NOT NULL,
  `outcome` varchar(32) NOT NULL,
  `project_id` int(11) DEFAULT NULL,
  `task_id` int(11) DEFAULT NULL,
  `before_summary` longtext CHARACTER SET utf8mb4 COLLATE utf8mb4_bin DEFAULT NULL CHECK (json_valid(`before_summary`)),
  `after_summary` longtext CHARACTER SET utf8mb4 COLLATE utf8mb4_bin DEFAULT NULL CHECK (json_valid(`after_summary`)),
  `correlation_id` char(36) DEFAULT NULL
) ENGINE=InnoDB DEFAULT CHARSET=utf8mb4 COLLATE=utf8mb4_unicode_ci;

-- --------------------------------------------------------

--
-- Table structure for table `project_task_statuses`
--

CREATE TABLE `project_task_statuses` (
  `status_id` int(11) NOT NULL,
  `status_name` varchar(100) NOT NULL,
  `completion_percentage` decimal(5,2) NOT NULL,
  `is_active` tinyint(1) NOT NULL DEFAULT 1,
  `created_at` datetime(6) NOT NULL DEFAULT current_timestamp(6),
  `updated_at` datetime(6) NOT NULL DEFAULT current_timestamp(6) ON UPDATE current_timestamp(6)
) ;

--
-- Dumping data for table `project_task_statuses`
--

INSERT INTO `project_task_statuses` (`status_id`, `status_name`, `completion_percentage`, `is_active`, `created_at`, `updated_at`) VALUES
(1, 'Not Started', 0.00, 1, '2026-11-22 23:20:19.355380', '2026-11-22 23:20:19.355380'),
(2, 'In Progress', 50.00, 1, '2026-11-22 23:20:19.355380', '2026-11-22 23:20:19.355380'),
(3, 'Completed', 100.00, 1, '2026-11-22 23:20:19.355380', '2026-11-22 23:20:19.355380'),
(4, 'Deferred', 0.00, 1, '2026-11-22 23:20:19.355380', '2026-11-22 23:20:19.355380'),
(5, 'Waiting on Someone Else', 0.00, 1, '2026-11-22 23:20:19.355380', '2026-11-22 23:20:19.355380');

-- Database-managed shared priority labels (stable IDs 1=Low, 2=Medium, 3=High)
CREATE TABLE `project_task_priorities` (
  `priority_id` tinyint unsigned NOT NULL,
  `priority_name` varchar(50) NOT NULL,
  `is_active` tinyint(1) NOT NULL DEFAULT 1,
  `created_at` datetime(6) NOT NULL DEFAULT current_timestamp(6),
  `updated_at` datetime(6) NOT NULL DEFAULT current_timestamp(6) ON UPDATE current_timestamp(6),
  PRIMARY KEY (`priority_id`),
  UNIQUE KEY `uq_project_task_priorities_name` (`priority_name`),
  CONSTRAINT `chk_project_task_priorities_stable_ids` CHECK (`priority_id` in (1,2,3))
);
INSERT INTO `project_task_priorities` (`priority_id`, `priority_name`, `is_active`) VALUES (1,'Low',1),(2,'Medium',1),(3,'High',1);

-- --------------------------------------------------------

--
-- Table structure for table `schema_migrations`
--

CREATE TABLE `schema_migrations` (
  `migration_id` varchar(100) NOT NULL,
  `checksum_sha256` char(64) NOT NULL,
  `state` varchar(32) NOT NULL,
  `recorded_at` datetime(6) NOT NULL DEFAULT current_timestamp(6)
) ENGINE=InnoDB DEFAULT CHARSET=utf8mb4 COLLATE=utf8mb4_unicode_ci;

--
-- Dumping data for table `schema_migrations`
--

INSERT INTO `schema_migrations` (`migration_id`, `checksum_sha256`, `state`, `recorded_at`) VALUES
('001_authentication_state', '2160a662cf4b567ad13af7612ee41448ebcdccc0352161288902b4178f56af81', 'applied', '2026-11-23 03:41:49.131836'),
('002_project_task_foundation', 'a18ab76cc2b12bfc663ff88837b7dc2a9a71b2a0f1872722b5801b025be5b0a4', 'adopted_verified', '2026-11-23 03:41:48.932082');

-- --------------------------------------------------------

--
-- Table structure for table `sync_operations`
--

CREATE TABLE `sync_operations` (
  `operation_id` char(36) NOT NULL,
  `employee_id` int(11) NOT NULL,
  `operation_type` varchar(100) NOT NULL,
  `request_hash` binary(32) NOT NULL,
  `result_json` longtext CHARACTER SET utf8mb4 COLLATE utf8mb4_bin DEFAULT NULL CHECK (json_valid(`result_json`)),
  `status` varchar(32) NOT NULL,
  `created_at` datetime(6) NOT NULL DEFAULT current_timestamp(6),
  `completed_at` datetime(6) DEFAULT NULL
) ;

-- --------------------------------------------------------

--
-- Table structure for table `tasks`
--

CREATE TABLE `tasks` (
  `task_id` int(11) NOT NULL,
  `project_id` int(11) NOT NULL,
  `title` varchar(255) NOT NULL,
  `priority` int(11) DEFAULT NULL,
  `status` int(11) DEFAULT NULL,
  `cost` decimal(15,2) DEFAULT NULL,
  `cost_in_days` decimal(15,2) DEFAULT NULL,
  `percentage_of_completion` decimal(5,2) DEFAULT NULL,
  `assigned_to` int(11) DEFAULT NULL,
  `description` varchar(500) DEFAULT NULL,
  `start_date` date DEFAULT NULL,
  `due_date` date DEFAULT NULL,
  `employee_id` int(11) DEFAULT NULL,
  `is_archived` tinyint(1) NOT NULL DEFAULT 0,
  `archived_at` datetime(6) DEFAULT NULL,
  `archived_by_employee_id` int(11) DEFAULT NULL,
  `record_version` bigint(20) UNSIGNED NOT NULL DEFAULT 1
) ;

--
-- Dumping data for table `tasks`
--

INSERT INTO `tasks` (`task_id`, `project_id`, `title`, `priority`, `status`, `cost`, `cost_in_days`, `percentage_of_completion`, `assigned_to`, `description`, `start_date`, `due_date`, `employee_id`, `is_archived`, `archived_at`, `archived_by_employee_id`, `record_version`) VALUES
(1, 1, 'Requirement Analysis', 1, 3, 30000.00, 10.00, 100.00, 1, 'Gather and document system requirements', '2026-01-01', '2026-01-10', 6, 0, NULL, NULL, 1),
(2, 1, 'Database Design', 1, 3, 40000.00, 12.00, 100.00, 2, 'Design database schema and relationships', '2026-01-11', '2026-01-22', 2, 0, NULL, NULL, 1),
(3, 1, 'UI/UX Design', 2, 3, 35000.00, 15.00, 100.00, 3, 'Create application interface designs', '2026-01-15', '2026-01-30', 3, 0, NULL, NULL, 1),
(4, 1, 'Backend Development', 1, 2, 100000.00, 30.00, 50.00, 2, 'Develop backend APIs and business logic', '2026-02-01', '2026-03-02', 2, 0, NULL, NULL, 1),
(5, 1, 'Frontend Development', 2, 2, 90000.00, 25.00, 50.00, 4, 'Develop frontend application interfaces', '2026-02-15', '2026-03-12', 4, 0, NULL, NULL, 1),
(6, 1, 'System Testing', 2, 1, 30000.00, 10.00, 0.00, 5, 'Perform complete system testing', '2026-03-15', '2026-03-25', 5, 0, NULL, NULL, 1),
(7, 2, 'Requirement Collection', 1, 3, 25000.00, 8.00, 100.00, 8, 'Collect e-commerce business requirements', '2026-02-01', '2026-02-09', 6, 0, NULL, NULL, 1),
(8, 2, 'Product Catalog Design', 2, 3, 30000.00, 10.00, 100.00, 3, 'Design product catalog and categories', '2026-02-10', '2026-02-20', 3, 0, NULL, NULL, 1),
(9, 2, 'Shopping Cart Development', 1, 2, 60000.00, 20.00, 50.00, 2, 'Implement shopping cart functionality', '2026-03-01', '2026-03-20', 2, 1, '2026-11-29 21:17:26.449369', 0, 2),
(10, 2, 'Payment Gateway Integration', 1, 2, 70000.00, 15.00, 50.00, 7, 'Integrate secure online payment gateway', '2026-03-10', '2026-03-25', 7, 0, NULL, NULL, 1),
(11, 2, 'Order Management', 2, 1, 45000.00, 12.00, 0.00, 9, 'Develop order processing functionality', '2026-04-01', '2026-04-13', 9, 0, NULL, NULL, 1),
(12, 2, 'E-Commerce Testing', 2, 1, 25000.00, 10.00, 0.00, 5, 'Test shopping and checkout workflows', '2026-04-15', '2026-04-25', 5, 0, NULL, NULL, 1),
(13, 3, 'Banking Requirements Analysis', 1, 3, 50000.00, 15.00, 100.00, 1, 'Analyze banking application requirements', '2026-03-01', '2026-03-15', 6, 0, NULL, NULL, 1),
(14, 3, 'Security Architecture', 1, 3, 70000.00, 20.00, 100.00, 2, 'Design secure application architecture', '2026-03-16', '2026-04-05', 2, 0, NULL, NULL, 1),
(15, 3, 'Mobile UI Design', 2, 2, 40000.00, 15.00, 50.00, 3, 'Design mobile application interfaces', '2026-04-01', '2026-04-15', 3, 0, NULL, NULL, 1),
(16, 3, 'Authentication Module', 1, 2, 90000.00, 25.00, 50.00, 7, 'Implement secure user authentication', '2026-04-10', '2026-05-05', 7, 0, NULL, NULL, 1),
(17, 3, 'Transaction Module', 1, 1, 120000.00, 30.00, 0.00, 2, 'Develop transaction management module', '2026-05-10', '2026-06-10', 2, 0, NULL, NULL, 1),
(18, 3, 'Security Testing', 1, 1, 50000.00, 15.00, 0.00, 5, 'Perform security and functional testing', '2026-06-15', '2026-06-30', 5, 0, NULL, NULL, 1),
(19, 4, 'Website Audit', 2, 3, 15000.00, 5.00, 100.00, 8, 'Analyze existing website structure', '2026-04-01', '2026-04-06', 6, 0, NULL, NULL, 1),
(20, 4, 'Wireframe Design', 2, 3, 20000.00, 8.00, 100.00, 3, 'Prepare website wireframes', '2026-04-07', '2026-04-15', 3, 0, NULL, NULL, 1),
(21, 4, 'Homepage Development', 1, 2, 35000.00, 12.00, 50.00, 4, 'Develop responsive homepage', '2026-04-16', '2026-04-28', 4, 0, NULL, NULL, 1),
(22, 4, 'Content Integration', 2, 2, 20000.00, 8.00, 50.00, 9, 'Add website content and media', '2026-04-20', '2026-04-28', 9, 0, NULL, NULL, 1),
(23, 4, 'SEO Optimization', 3, 1, 15000.00, 6.00, 0.00, 7, 'Optimize website for search engines', '2026-05-01', '2026-05-07', 7, 0, NULL, NULL, 1),
(24, 4, 'Website Deployment', 1, 1, 25000.00, 5.00, 0.00, 4, 'Deploy website to production server', '2026-05-10', '2026-05-15', 4, 0, NULL, NULL, 1),
(25, 5, 'Inventory Requirements', 1, 3, 30000.00, 10.00, 100.00, 1, 'Gather warehouse and inventory requirements', '2026-05-01', '2026-05-11', 6, 0, NULL, NULL, 1),
(26, 5, 'Database Architecture', 1, 3, 40000.00, 12.00, 100.00, 9, 'Design inventory database architecture', '2026-05-12', '2026-05-24', 9, 0, NULL, NULL, 1),
(27, 5, 'Product Management Module', 2, 2, 55000.00, 20.00, 50.00, 2, 'Develop product management functionality', '2026-05-25', '2026-06-14', 2, 0, NULL, NULL, 1),
(28, 5, 'Stock Management Module', 1, 2, 65000.00, 25.00, 50.00, 7, 'Develop stock tracking functionality', '2026-06-01', '2026-06-26', 7, 0, NULL, NULL, 1),
(29, 5, 'Reporting Dashboard', 2, 1, 35000.00, 15.00, 0.00, 4, 'Develop inventory reporting dashboard', '2026-07-01', '2026-07-16', 4, 0, NULL, NULL, 1),
(30, 5, 'System Deployment', 1, 1, 30000.00, 8.00, 0.00, 5, 'Deploy inventory management system', '2026-07-20', '2026-07-28', 5, 0, NULL, NULL, 1),
(31, 5, 'New Task', 2, 1, 3.00, 100.00, 0.00, 5, NULL, '2026-05-01', '2027-01-31', 0, 0, NULL, NULL, 1),
(32, 5, 'New Task', 2, 1, 3.00, 100.00, 0.00, 5, NULL, '2026-05-01', '2027-01-31', 0, 0, NULL, NULL, 1),
(33, 5, 'New Task', 2, 1, 3.00, 100.00, 0.00, 5, NULL, '2026-05-01', '2027-01-31', 0, 0, NULL, NULL, 1),
(34, 5, 'New Task', 2, 1, 3.00, 100.00, 0.00, 5, NULL, '2026-05-01', '2027-01-31', 0, 0, NULL, NULL, 1),
(35, 5, 'New Task', 2, 1, 3.00, 100.00, 0.00, 5, NULL, '2026-05-01', '2027-01-31', 0, 0, NULL, NULL, 1),
(36, 5, 'New Task', 2, 1, 3.00, 100.00, 0.00, 5, NULL, '2026-05-01', '2027-01-31', 0, 0, NULL, NULL, 1),
(37, 6, 'Task A', 3, 2, 200.00, 4.00, 50.00, 5, 'Dummy', '2026-11-30', '2026-11-30', 0, 1, '2026-11-29 21:13:18.392499', 0, 2);

--
-- Indexes for dumped tables
--

--
-- Indexes for table `auth_sessions`
--
ALTER TABLE `auth_sessions`
  ADD PRIMARY KEY (`session_id`),
  ADD KEY `ix_auth_sessions_employee_expiry` (`employee_id`,`expires_at`),
  ADD KEY `ix_auth_sessions_expiry` (`expires_at`);

--
-- Indexes for table `currencies`
--
ALTER TABLE `currencies`
  ADD PRIMARY KEY (`currency_code`);

--
-- Indexes for table `employees`
--
ALTER TABLE `employees`
  ADD PRIMARY KEY (`employee_id`),
  ADD UNIQUE KEY `uq_employees_username` (`username`),
  ADD UNIQUE KEY `uq_employees_email` (`email`);

--
-- Indexes for table `password_reset_tokens`
--
ALTER TABLE `password_reset_tokens`
  ADD PRIMARY KEY (`token_hash`),
  ADD KEY `ix_password_reset_tokens_employee_expiry` (`employee_id`,`expires_at`);

--
-- Indexes for table `projects`
--
ALTER TABLE `projects`
  ADD PRIMARY KEY (`project_id`),
  ADD KEY `fk_projects_employee` (`employee_id`),
  ADD KEY `ix_projects_active` (`is_archived`,`project_id`),
  ADD KEY `ix_projects_category` (`category_id`),
  ADD KEY `ix_projects_archived_by` (`archived_by_employee_id`),
  ADD KEY `fk_projects_currency` (`currency_code`),
  ADD KEY `fk_projects_status` (`status`);

--
-- Indexes for table `project_categories`
--
ALTER TABLE `project_categories`
  ADD PRIMARY KEY (`category_id`),
  ADD UNIQUE KEY `uq_project_categories_name` (`category_name`);

--
-- Indexes for table `project_task_audit_events`
--
ALTER TABLE `project_task_audit_events`
  ADD PRIMARY KEY (`audit_event_id`),
  ADD KEY `ix_audit_target` (`target_type`,`target_id`,`occurred_at`),
  ADD KEY `ix_audit_project` (`project_id`,`occurred_at`),
  ADD KEY `ix_audit_task` (`task_id`,`occurred_at`),
  ADD KEY `ix_audit_actor` (`actor_employee_id`,`occurred_at`);

--
-- Indexes for table `project_task_statuses`
--
ALTER TABLE `project_task_statuses`
  ADD PRIMARY KEY (`status_id`),
  ADD UNIQUE KEY `uq_project_task_statuses_name` (`status_name`);

--
-- Indexes for table `schema_migrations`
--
ALTER TABLE `schema_migrations`
  ADD PRIMARY KEY (`migration_id`);

--
-- Indexes for table `sync_operations`
--
ALTER TABLE `sync_operations`
  ADD PRIMARY KEY (`operation_id`),
  ADD KEY `ix_sync_operations_employee` (`employee_id`,`created_at`);

--
-- Indexes for table `tasks`
--
ALTER TABLE `tasks`
  ADD PRIMARY KEY (`task_id`),
  ADD KEY `fk_tasks_employee` (`employee_id`),
  ADD KEY `ix_tasks_project_active` (`project_id`,`is_archived`),
  ADD KEY `ix_tasks_assignee_active` (`assigned_to`,`is_archived`),
  ADD KEY `ix_tasks_archived_by` (`archived_by_employee_id`),
  ADD KEY `fk_tasks_status` (`status`);

--
-- AUTO_INCREMENT for dumped tables
--

--
-- AUTO_INCREMENT for table `employees`
--
ALTER TABLE `employees`
  MODIFY `employee_id` int(11) NOT NULL AUTO_INCREMENT;

--
-- AUTO_INCREMENT for table `projects`
--
ALTER TABLE `projects`
  MODIFY `project_id` int(11) NOT NULL AUTO_INCREMENT;

--
-- AUTO_INCREMENT for table `project_categories`
--
ALTER TABLE `project_categories`
  MODIFY `category_id` int(11) NOT NULL AUTO_INCREMENT, AUTO_INCREMENT=2;

--
-- AUTO_INCREMENT for table `project_task_audit_events`
--
ALTER TABLE `project_task_audit_events`
  MODIFY `audit_event_id` bigint(20) UNSIGNED NOT NULL AUTO_INCREMENT;

--
-- AUTO_INCREMENT for table `project_task_statuses`
--
ALTER TABLE `project_task_statuses`
  MODIFY `status_id` int(11) NOT NULL AUTO_INCREMENT;

--
-- AUTO_INCREMENT for table `tasks`
--
ALTER TABLE `tasks`
  MODIFY `task_id` int(11) NOT NULL AUTO_INCREMENT;

--
-- Constraints for dumped tables
--

--
-- Constraints for table `auth_sessions`
--
ALTER TABLE `auth_sessions`
  ADD CONSTRAINT `fk_auth_sessions_employee` FOREIGN KEY (`employee_id`) REFERENCES `employees` (`employee_id`) ON DELETE CASCADE;

--
-- Constraints for table `password_reset_tokens`
--
ALTER TABLE `password_reset_tokens`
  ADD CONSTRAINT `fk_password_reset_tokens_employee` FOREIGN KEY (`employee_id`) REFERENCES `employees` (`employee_id`) ON DELETE CASCADE;

--
-- Constraints for table `projects`
--
ALTER TABLE `projects`
  ADD CONSTRAINT `fk_projects_archived_by` FOREIGN KEY (`archived_by_employee_id`) REFERENCES `employees` (`employee_id`),
  ADD CONSTRAINT `fk_projects_category` FOREIGN KEY (`category_id`) REFERENCES `project_categories` (`category_id`),
  ADD CONSTRAINT `fk_projects_currency` FOREIGN KEY (`currency_code`) REFERENCES `currencies` (`currency_code`),
  ADD CONSTRAINT `fk_projects_employee` FOREIGN KEY (`employee_id`) REFERENCES `employees` (`employee_id`),
  ADD CONSTRAINT `fk_projects_status` FOREIGN KEY (`status`) REFERENCES `project_task_statuses` (`status_id`);

--
-- Constraints for table `sync_operations`
--
ALTER TABLE `sync_operations`
  ADD CONSTRAINT `fk_sync_operations_employee` FOREIGN KEY (`employee_id`) REFERENCES `employees` (`employee_id`);

--
-- Constraints for table `tasks`
--
ALTER TABLE `tasks`
  ADD CONSTRAINT `fk_tasks_archived_by` FOREIGN KEY (`archived_by_employee_id`) REFERENCES `employees` (`employee_id`),
  ADD CONSTRAINT `fk_tasks_assigned_to` FOREIGN KEY (`assigned_to`) REFERENCES `employees` (`employee_id`),
  ADD CONSTRAINT `fk_tasks_employee` FOREIGN KEY (`employee_id`) REFERENCES `employees` (`employee_id`),
  ADD CONSTRAINT `fk_tasks_project` FOREIGN KEY (`project_id`) REFERENCES `projects` (`project_id`),
  ADD CONSTRAINT `fk_tasks_status` FOREIGN KEY (`status`) REFERENCES `project_task_statuses` (`status_id`);
COMMIT;

/*!40101 SET CHARACTER_SET_CLIENT=@OLD_CHARACTER_SET_CLIENT */;
/*!40101 SET CHARACTER_SET_RESULTS=@OLD_CHARACTER_SET_RESULTS */;
/*!40101 SET COLLATION_CONNECTION=@OLD_COLLATION_CONNECTION */;
