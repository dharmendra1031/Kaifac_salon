USE [master]
GO
/****** Object:  Database [KeifacSalonDB]    Script Date: 21/11/2026 01:38:05 م ******/
CREATE DATABASE [KeifacSalonDB]
 CONTAINMENT = NONE
 ON  PRIMARY 
( NAME = N'KeifacSalonDB', FILENAME = N'C:\Program Files\Microsoft SQL Server\MSSQL15.MSSQLSERVER\MSSQL\DATA\KeifacSalonDB.mdf' , SIZE = 73728KB , MAXSIZE = UNLIMITED, FILEGROWTH = 65536KB )
 LOG ON 
( NAME = N'KeifacSalonDB_log', FILENAME = N'C:\Program Files\Microsoft SQL Server\MSSQL15.MSSQLSERVER\MSSQL\DATA\KeifacSalonDB_log.ldf' , SIZE = 73728KB , MAXSIZE = 2048GB , FILEGROWTH = 65536KB )
 WITH CATALOG_COLLATION = DATABASE_DEFAULT
GO
ALTER DATABASE [KeifacSalonDB] SET COMPATIBILITY_LEVEL = 150
GO
IF (1 = FULLTEXTSERVICEPROPERTY('IsFullTextInstalled'))
begin
EXEC [KeifacSalonDB].[dbo].[sp_fulltext_database] @action = 'enable'
end
GO
ALTER DATABASE [KeifacSalonDB] SET ANSI_NULL_DEFAULT OFF 
GO
ALTER DATABASE [KeifacSalonDB] SET ANSI_NULLS OFF 
GO
ALTER DATABASE [KeifacSalonDB] SET ANSI_PADDING OFF 
GO
ALTER DATABASE [KeifacSalonDB] SET ANSI_WARNINGS OFF 
GO
ALTER DATABASE [KeifacSalonDB] SET ARITHABORT OFF 
GO
ALTER DATABASE [KeifacSalonDB] SET AUTO_CLOSE OFF 
GO
ALTER DATABASE [KeifacSalonDB] SET AUTO_SHRINK OFF 
GO
ALTER DATABASE [KeifacSalonDB] SET AUTO_UPDATE_STATISTICS ON 
GO
ALTER DATABASE [KeifacSalonDB] SET CURSOR_CLOSE_ON_COMMIT OFF 
GO
ALTER DATABASE [KeifacSalonDB] SET CURSOR_DEFAULT  GLOBAL 
GO
ALTER DATABASE [KeifacSalonDB] SET CONCAT_NULL_YIELDS_NULL OFF 
GO
ALTER DATABASE [KeifacSalonDB] SET NUMERIC_ROUNDABORT OFF 
GO
ALTER DATABASE [KeifacSalonDB] SET QUOTED_IDENTIFIER OFF 
GO
ALTER DATABASE [KeifacSalonDB] SET RECURSIVE_TRIGGERS OFF 
GO
ALTER DATABASE [KeifacSalonDB] SET  DISABLE_BROKER 
GO
ALTER DATABASE [KeifacSalonDB] SET AUTO_UPDATE_STATISTICS_ASYNC OFF 
GO
ALTER DATABASE [KeifacSalonDB] SET DATE_CORRELATION_OPTIMIZATION OFF 
GO
ALTER DATABASE [KeifacSalonDB] SET TRUSTWORTHY OFF 
GO
ALTER DATABASE [KeifacSalonDB] SET ALLOW_SNAPSHOT_ISOLATION OFF 
GO
ALTER DATABASE [KeifacSalonDB] SET PARAMETERIZATION SIMPLE 
GO
ALTER DATABASE [KeifacSalonDB] SET READ_COMMITTED_SNAPSHOT ON 
GO
ALTER DATABASE [KeifacSalonDB] SET HONOR_BROKER_PRIORITY OFF 
GO
ALTER DATABASE [KeifacSalonDB] SET RECOVERY FULL 
GO
ALTER DATABASE [KeifacSalonDB] SET  MULTI_USER 
GO
ALTER DATABASE [KeifacSalonDB] SET PAGE_VERIFY CHECKSUM  
GO
ALTER DATABASE [KeifacSalonDB] SET DB_CHAINING OFF 
GO
ALTER DATABASE [KeifacSalonDB] SET FILESTREAM( NON_TRANSACTED_ACCESS = OFF ) 
GO
ALTER DATABASE [KeifacSalonDB] SET TARGET_RECOVERY_TIME = 60 SECONDS 
GO
ALTER DATABASE [KeifacSalonDB] SET DELAYED_DURABILITY = DISABLED 
GO
ALTER DATABASE [KeifacSalonDB] SET ACCELERATED_DATABASE_RECOVERY = OFF  
GO
ALTER DATABASE [KeifacSalonDB] SET QUERY_STORE = OFF
GO
USE [KeifacSalonDB]
GO
/****** Object:  Table [dbo].[__EFMigrationsHistory]    Script Date: 21/11/2026 01:38:05 م ******/
SET ANSI_NULLS ON
GO
SET QUOTED_IDENTIFIER ON
GO
CREATE TABLE [dbo].[__EFMigrationsHistory](
	[MigrationId] [nvarchar](150) NOT NULL,
	[ProductVersion] [nvarchar](32) NOT NULL,
 CONSTRAINT [PK___EFMigrationsHistory] PRIMARY KEY CLUSTERED 
(
	[MigrationId] ASC
)WITH (PAD_INDEX = OFF, STATISTICS_NORECOMPUTE = OFF, IGNORE_DUP_KEY = OFF, ALLOW_ROW_LOCKS = ON, ALLOW_PAGE_LOCKS = ON, OPTIMIZE_FOR_SEQUENTIAL_KEY = OFF) ON [PRIMARY]
) ON [PRIMARY]
GO
/****** Object:  Table [dbo].[app_users]    Script Date: 21/11/2026 01:38:05 م ******/
SET ANSI_NULLS ON
GO
SET QUOTED_IDENTIFIER ON
GO
CREATE TABLE [dbo].[app_users](
	[id] [bigint] IDENTITY(1,1) NOT NULL,
	[avatar_url] [nvarchar](500) NULL,
	[salon_id] [bigint] NOT NULL,
	[employee_id] [bigint] NULL,
	[customer_id] [bigint] NULL,
	[full_name] [nvarchar](160) NOT NULL,
	[email_normalized] [nvarchar](254) NULL,
	[phone_normalized] [nvarchar](30) NULL,
	[password_hash] [nvarchar](500) NOT NULL,
	[user_type] [nvarchar](30) NOT NULL,
	[auth_version] [int] NOT NULL,
	[last_login_at_utc] [datetime2](6) NULL,
	[created_at_utc] [datetime2](6) NOT NULL,
	[updated_at_utc] [datetime2](6) NULL,
	[version_number] [bigint] NOT NULL,
	[created_by_user_id] [bigint] NULL,
	[updated_by_user_id] [bigint] NULL,
	[is_active] [bit] NOT NULL,
	[deleted_at_utc] [datetime2](6) NULL,
 CONSTRAINT [PK_app_users] PRIMARY KEY CLUSTERED 
(
	[id] ASC
)WITH (PAD_INDEX = OFF, STATISTICS_NORECOMPUTE = OFF, IGNORE_DUP_KEY = OFF, ALLOW_ROW_LOCKS = ON, ALLOW_PAGE_LOCKS = ON, OPTIMIZE_FOR_SEQUENTIAL_KEY = OFF) ON [PRIMARY],
 CONSTRAINT [AK_app_users_id_salon_id] UNIQUE NONCLUSTERED 
(
	[id] ASC,
	[salon_id] ASC
)WITH (PAD_INDEX = OFF, STATISTICS_NORECOMPUTE = OFF, IGNORE_DUP_KEY = OFF, ALLOW_ROW_LOCKS = ON, ALLOW_PAGE_LOCKS = ON, OPTIMIZE_FOR_SEQUENTIAL_KEY = OFF) ON [PRIMARY]
) ON [PRIMARY]
GO
/****** Object:  Table [dbo].[appointment_service_employees]    Script Date: 21/11/2026 01:38:05 م ******/
SET ANSI_NULLS ON
GO
SET QUOTED_IDENTIFIER ON
GO
CREATE TABLE [dbo].[appointment_service_employees](
	[id] [bigint] IDENTITY(1,1) NOT NULL,
	[salon_id] [bigint] NOT NULL,
	[appointment_service_id] [bigint] NOT NULL,
	[employee_id] [bigint] NOT NULL,
	[is_primary] [bit] NOT NULL,
	[role_code] [nvarchar](50) NULL,
	[contribution_method] [nvarchar](30) NOT NULL,
	[contribution_value] [decimal](9, 4) NULL,
	[assigned_start_at_utc] [datetime2](6) NOT NULL,
	[assigned_end_at_utc] [datetime2](6) NOT NULL,
	[deleted_at_utc] [datetime2](6) NULL,
	[created_at_utc] [datetime2](6) NOT NULL,
	[updated_at_utc] [datetime2](6) NULL,
	[version_number] [bigint] NOT NULL,
	[created_by_user_id] [bigint] NULL,
	[updated_by_user_id] [bigint] NULL,
 CONSTRAINT [PK_appointment_service_employees] PRIMARY KEY CLUSTERED 
(
	[id] ASC
)WITH (PAD_INDEX = OFF, STATISTICS_NORECOMPUTE = OFF, IGNORE_DUP_KEY = OFF, ALLOW_ROW_LOCKS = ON, ALLOW_PAGE_LOCKS = ON, OPTIMIZE_FOR_SEQUENTIAL_KEY = OFF) ON [PRIMARY]
) ON [PRIMARY]
GO
/****** Object:  Table [dbo].[appointment_services]    Script Date: 21/11/2026 01:38:05 م ******/
SET ANSI_NULLS ON
GO
SET QUOTED_IDENTIFIER ON
GO
CREATE TABLE [dbo].[appointment_services](
	[id] [bigint] IDENTITY(1,1) NOT NULL,
	[salon_id] [bigint] NOT NULL,
	[appointment_id] [bigint] NOT NULL,
	[service_id] [bigint] NOT NULL,
	[service_code_snapshot] [nvarchar](50) NOT NULL,
	[service_name_english_snapshot] [nvarchar](160) NOT NULL,
	[service_name_arabic_snapshot] [nvarchar](160) NOT NULL,
	[duration_minutes_snapshot] [int] NOT NULL,
	[unit_price_snapshot] [decimal](19, 4) NOT NULL,
	[quantity] [int] NOT NULL,
	[line_start_at_utc] [datetime2](6) NOT NULL,
	[line_end_at_utc] [datetime2](6) NOT NULL,
	[status] [nvarchar](30) NOT NULL,
	[display_order] [int] NOT NULL,
	[notes] [nvarchar](1000) NULL,
	[deleted_at_utc] [datetime2](6) NULL,
	[created_at_utc] [datetime2](6) NOT NULL,
	[updated_at_utc] [datetime2](6) NULL,
	[version_number] [bigint] NOT NULL,
	[created_by_user_id] [bigint] NULL,
	[updated_by_user_id] [bigint] NULL,
 CONSTRAINT [PK_appointment_services] PRIMARY KEY CLUSTERED 
(
	[id] ASC
)WITH (PAD_INDEX = OFF, STATISTICS_NORECOMPUTE = OFF, IGNORE_DUP_KEY = OFF, ALLOW_ROW_LOCKS = ON, ALLOW_PAGE_LOCKS = ON, OPTIMIZE_FOR_SEQUENTIAL_KEY = OFF) ON [PRIMARY],
 CONSTRAINT [AK_appointment_services_id_salon_id] UNIQUE NONCLUSTERED 
(
	[id] ASC,
	[salon_id] ASC
)WITH (PAD_INDEX = OFF, STATISTICS_NORECOMPUTE = OFF, IGNORE_DUP_KEY = OFF, ALLOW_ROW_LOCKS = ON, ALLOW_PAGE_LOCKS = ON, OPTIMIZE_FOR_SEQUENTIAL_KEY = OFF) ON [PRIMARY],
 CONSTRAINT [AK_appointment_services_id_salon_id_appointment_id_service_id] UNIQUE NONCLUSTERED 
(
	[id] ASC,
	[salon_id] ASC,
	[appointment_id] ASC,
	[service_id] ASC
)WITH (PAD_INDEX = OFF, STATISTICS_NORECOMPUTE = OFF, IGNORE_DUP_KEY = OFF, ALLOW_ROW_LOCKS = ON, ALLOW_PAGE_LOCKS = ON, OPTIMIZE_FOR_SEQUENTIAL_KEY = OFF) ON [PRIMARY]
) ON [PRIMARY]
GO
/****** Object:  Table [dbo].[appointment_status_history]    Script Date: 21/11/2026 01:38:05 م ******/
SET ANSI_NULLS ON
GO
SET QUOTED_IDENTIFIER ON
GO
CREATE TABLE [dbo].[appointment_status_history](
	[id] [bigint] IDENTITY(1,1) NOT NULL,
	[salon_id] [bigint] NOT NULL,
	[appointment_id] [bigint] NOT NULL,
	[from_status] [nvarchar](30) NULL,
	[to_status] [nvarchar](30) NOT NULL,
	[reason] [nvarchar](1000) NULL,
	[changed_at_utc] [datetime2](6) NOT NULL,
	[changed_by_user_id] [bigint] NULL,
	[branch_id_snapshot] [bigint] NOT NULL,
	[metadata_json] [nvarchar](4000) NULL,
	[created_at_utc] [datetime2](6) NOT NULL,
	[updated_at_utc] [datetime2](6) NULL,
	[version_number] [bigint] NOT NULL,
 CONSTRAINT [PK_appointment_status_history] PRIMARY KEY CLUSTERED 
(
	[id] ASC
)WITH (PAD_INDEX = OFF, STATISTICS_NORECOMPUTE = OFF, IGNORE_DUP_KEY = OFF, ALLOW_ROW_LOCKS = ON, ALLOW_PAGE_LOCKS = ON, OPTIMIZE_FOR_SEQUENTIAL_KEY = OFF) ON [PRIMARY]
) ON [PRIMARY]
GO
/****** Object:  Table [dbo].[appointments]    Script Date: 21/11/2026 01:38:05 م ******/
SET ANSI_NULLS ON
GO
SET QUOTED_IDENTIFIER ON
GO
CREATE TABLE [dbo].[appointments](
	[id] [bigint] IDENTITY(1,1) NOT NULL,
	[salon_id] [bigint] NOT NULL,
	[branch_id] [bigint] NOT NULL,
	[appointment_number] [nvarchar](50) NOT NULL,
	[customer_id] [bigint] NULL,
	[guest_name] [nvarchar](160) NULL,
	[guest_mobile_normalized] [nvarchar](30) NULL,
	[source] [nvarchar](30) NOT NULL,
	[status] [nvarchar](30) NOT NULL,
	[local_appointment_date] [date] NOT NULL,
	[start_at_utc] [datetime2](6) NOT NULL,
	[end_at_utc] [datetime2](6) NOT NULL,
	[time_zone_id_snapshot] [nvarchar](100) NOT NULL,
	[local_start_time_snapshot] [time](7) NOT NULL,
	[local_end_time_snapshot] [time](7) NOT NULL,
	[notes] [nvarchar](2000) NULL,
	[customer_notes_snapshot] [nvarchar](1000) NULL,
	[cancellation_reason] [nvarchar](1000) NULL,
	[no_show_reason] [nvarchar](1000) NULL,
	[checked_in_at_utc] [datetime2](6) NULL,
	[started_at_utc] [datetime2](6) NULL,
	[completed_at_utc] [datetime2](6) NULL,
	[cancelled_at_utc] [datetime2](6) NULL,
	[deleted_at_utc] [datetime2](6) NULL,
	[created_at_utc] [datetime2](6) NOT NULL,
	[updated_at_utc] [datetime2](6) NULL,
	[version_number] [bigint] NOT NULL,
	[created_by_user_id] [bigint] NULL,
	[updated_by_user_id] [bigint] NULL,
 CONSTRAINT [PK_appointments] PRIMARY KEY CLUSTERED 
(
	[id] ASC
)WITH (PAD_INDEX = OFF, STATISTICS_NORECOMPUTE = OFF, IGNORE_DUP_KEY = OFF, ALLOW_ROW_LOCKS = ON, ALLOW_PAGE_LOCKS = ON, OPTIMIZE_FOR_SEQUENTIAL_KEY = OFF) ON [PRIMARY],
 CONSTRAINT [AK_appointments_id_salon_id] UNIQUE NONCLUSTERED 
(
	[id] ASC,
	[salon_id] ASC
)WITH (PAD_INDEX = OFF, STATISTICS_NORECOMPUTE = OFF, IGNORE_DUP_KEY = OFF, ALLOW_ROW_LOCKS = ON, ALLOW_PAGE_LOCKS = ON, OPTIMIZE_FOR_SEQUENTIAL_KEY = OFF) ON [PRIMARY],
 CONSTRAINT [AK_appointments_id_salon_id_branch_id] UNIQUE NONCLUSTERED 
(
	[id] ASC,
	[salon_id] ASC,
	[branch_id] ASC
)WITH (PAD_INDEX = OFF, STATISTICS_NORECOMPUTE = OFF, IGNORE_DUP_KEY = OFF, ALLOW_ROW_LOCKS = ON, ALLOW_PAGE_LOCKS = ON, OPTIMIZE_FOR_SEQUENTIAL_KEY = OFF) ON [PRIMARY]
) ON [PRIMARY]
GO
/****** Object:  Table [dbo].[attendance_records]    Script Date: 21/11/2026 01:38:05 م ******/
SET ANSI_NULLS ON
GO
SET QUOTED_IDENTIFIER ON
GO
CREATE TABLE [dbo].[attendance_records](
	[id] [bigint] IDENTITY(1,1) NOT NULL,
	[salon_id] [bigint] NOT NULL,
	[branch_id] [bigint] NOT NULL,
	[employee_id] [bigint] NOT NULL,
	[local_attendance_date] [date] NOT NULL,
	[status] [nvarchar](30) NOT NULL,
	[check_in_at_utc] [datetime2](6) NULL,
	[check_out_at_utc] [datetime2](6) NULL,
	[scheduled_minutes] [int] NOT NULL,
	[worked_minutes] [int] NOT NULL,
	[break_minutes] [int] NOT NULL,
	[late_minutes] [int] NOT NULL,
	[overtime_minutes] [int] NOT NULL,
	[source] [nvarchar](30) NOT NULL,
	[notes] [nvarchar](1000) NULL,
	[created_at_utc] [datetime2](6) NOT NULL,
	[updated_at_utc] [datetime2](6) NULL,
	[version_number] [bigint] NOT NULL,
	[created_by_user_id] [bigint] NULL,
	[updated_by_user_id] [bigint] NULL,
 CONSTRAINT [PK_attendance_records] PRIMARY KEY CLUSTERED 
(
	[id] ASC
)WITH (PAD_INDEX = OFF, STATISTICS_NORECOMPUTE = OFF, IGNORE_DUP_KEY = OFF, ALLOW_ROW_LOCKS = ON, ALLOW_PAGE_LOCKS = ON, OPTIMIZE_FOR_SEQUENTIAL_KEY = OFF) ON [PRIMARY]
) ON [PRIMARY]
GO
/****** Object:  Table [dbo].[audit_logs]    Script Date: 21/11/2026 01:38:05 م ******/
SET ANSI_NULLS ON
GO
SET QUOTED_IDENTIFIER ON
GO
CREATE TABLE [dbo].[audit_logs](
	[id] [bigint] IDENTITY(1,1) NOT NULL,
	[salon_id] [bigint] NULL,
	[branch_id] [bigint] NULL,
	[user_id] [bigint] NULL,
	[action] [nvarchar](100) NOT NULL,
	[entity_name] [nvarchar](120) NOT NULL,
	[entity_id] [nvarchar](100) NULL,
	[metadata_json] [nvarchar](max) NULL,
	[ip_address] [nvarchar](64) NULL,
	[created_at_utc] [datetime2](6) NOT NULL,
	[updated_at_utc] [datetime2](6) NULL,
	[version_number] [bigint] NOT NULL,
 CONSTRAINT [PK_audit_logs] PRIMARY KEY CLUSTERED 
(
	[id] ASC
)WITH (PAD_INDEX = OFF, STATISTICS_NORECOMPUTE = OFF, IGNORE_DUP_KEY = OFF, ALLOW_ROW_LOCKS = ON, ALLOW_PAGE_LOCKS = ON, OPTIMIZE_FOR_SEQUENTIAL_KEY = OFF) ON [PRIMARY]
) ON [PRIMARY] TEXTIMAGE_ON [PRIMARY]
GO
/****** Object:  Table [dbo].[branch_membership_plans]    Script Date: 21/11/2026 01:38:05 م ******/
SET ANSI_NULLS ON
GO
SET QUOTED_IDENTIFIER ON
GO
CREATE TABLE [dbo].[branch_membership_plans](
	[id] [bigint] IDENTITY(1,1) NOT NULL,
	[salon_id] [bigint] NOT NULL,
	[branch_id] [bigint] NOT NULL,
	[membership_plan_id] [bigint] NOT NULL,
	[override_price] [decimal](19, 4) NULL,
	[created_at_utc] [datetime2](6) NOT NULL,
	[updated_at_utc] [datetime2](6) NULL,
	[version_number] [bigint] NOT NULL,
	[created_by_user_id] [bigint] NULL,
	[updated_by_user_id] [bigint] NULL,
	[is_active] [bit] NOT NULL,
	[deleted_at_utc] [datetime2](6) NULL,
 CONSTRAINT [PK_branch_membership_plans] PRIMARY KEY CLUSTERED 
(
	[id] ASC
)WITH (PAD_INDEX = OFF, STATISTICS_NORECOMPUTE = OFF, IGNORE_DUP_KEY = OFF, ALLOW_ROW_LOCKS = ON, ALLOW_PAGE_LOCKS = ON, OPTIMIZE_FOR_SEQUENTIAL_KEY = OFF) ON [PRIMARY]
) ON [PRIMARY]
GO
/****** Object:  Table [dbo].[branch_module_overrides]    Script Date: 21/11/2026 01:38:05 م ******/
SET ANSI_NULLS ON
GO
SET QUOTED_IDENTIFIER ON
GO
CREATE TABLE [dbo].[branch_module_overrides](
	[id] [bigint] IDENTITY(1,1) NOT NULL,
	[branch_id] [bigint] NOT NULL,
	[module_id] [bigint] NOT NULL,
	[is_enabled] [bit] NOT NULL,
	[override_salon_setting] [bit] NOT NULL,
	[created_at_utc] [datetime2](6) NOT NULL,
	[updated_at_utc] [datetime2](6) NULL,
	[version_number] [bigint] NOT NULL,
	[created_by_user_id] [bigint] NULL,
	[updated_by_user_id] [bigint] NULL,
 CONSTRAINT [PK_branch_module_overrides] PRIMARY KEY CLUSTERED 
(
	[id] ASC
)WITH (PAD_INDEX = OFF, STATISTICS_NORECOMPUTE = OFF, IGNORE_DUP_KEY = OFF, ALLOW_ROW_LOCKS = ON, ALLOW_PAGE_LOCKS = ON, OPTIMIZE_FOR_SEQUENTIAL_KEY = OFF) ON [PRIMARY]
) ON [PRIMARY]
GO
/****** Object:  Table [dbo].[branch_payment_method_overrides]    Script Date: 21/11/2026 01:38:05 م ******/
SET ANSI_NULLS ON
GO
SET QUOTED_IDENTIFIER ON
GO
CREATE TABLE [dbo].[branch_payment_method_overrides](
	[id] [bigint] IDENTITY(1,1) NOT NULL,
	[branch_id] [bigint] NOT NULL,
	[payment_method_id] [bigint] NOT NULL,
	[is_enabled] [bit] NOT NULL,
	[display_order] [int] NULL,
	[created_at_utc] [datetime2](6) NOT NULL,
	[updated_at_utc] [datetime2](6) NULL,
	[version_number] [bigint] NOT NULL,
	[created_by_user_id] [bigint] NULL,
	[updated_by_user_id] [bigint] NULL,
 CONSTRAINT [PK_branch_payment_method_overrides] PRIMARY KEY CLUSTERED 
(
	[id] ASC
)WITH (PAD_INDEX = OFF, STATISTICS_NORECOMPUTE = OFF, IGNORE_DUP_KEY = OFF, ALLOW_ROW_LOCKS = ON, ALLOW_PAGE_LOCKS = ON, OPTIMIZE_FOR_SEQUENTIAL_KEY = OFF) ON [PRIMARY]
) ON [PRIMARY]
GO
/****** Object:  Table [dbo].[branch_product_settings]    Script Date: 21/11/2026 01:38:05 م ******/
SET ANSI_NULLS ON
GO
SET QUOTED_IDENTIFIER ON
GO
CREATE TABLE [dbo].[branch_product_settings](
	[id] [bigint] IDENTITY(1,1) NOT NULL,
	[salon_id] [bigint] NOT NULL,
	[branch_id] [bigint] NOT NULL,
	[product_id] [bigint] NOT NULL,
	[override_price] [decimal](19, 4) NULL,
	[reorder_level] [decimal](19, 4) NOT NULL,
	[is_available_for_sale] [bit] NOT NULL,
	[created_at_utc] [datetime2](6) NOT NULL,
	[updated_at_utc] [datetime2](6) NULL,
	[version_number] [bigint] NOT NULL,
	[created_by_user_id] [bigint] NULL,
	[updated_by_user_id] [bigint] NULL,
	[is_active] [bit] NOT NULL,
	[deleted_at_utc] [datetime2](6) NULL,
 CONSTRAINT [PK_branch_product_settings] PRIMARY KEY CLUSTERED 
(
	[id] ASC
)WITH (PAD_INDEX = OFF, STATISTICS_NORECOMPUTE = OFF, IGNORE_DUP_KEY = OFF, ALLOW_ROW_LOCKS = ON, ALLOW_PAGE_LOCKS = ON, OPTIMIZE_FOR_SEQUENTIAL_KEY = OFF) ON [PRIMARY]
) ON [PRIMARY]
GO
/****** Object:  Table [dbo].[branch_service_availability]    Script Date: 21/11/2026 01:38:05 م ******/
SET ANSI_NULLS ON
GO
SET QUOTED_IDENTIFIER ON
GO
CREATE TABLE [dbo].[branch_service_availability](
	[id] [bigint] IDENTITY(1,1) NOT NULL,
	[salon_id] [bigint] NOT NULL,
	[branch_id] [bigint] NOT NULL,
	[service_id] [bigint] NOT NULL,
	[created_at_utc] [datetime2](6) NOT NULL,
	[updated_at_utc] [datetime2](6) NULL,
	[version_number] [bigint] NOT NULL,
	[created_by_user_id] [bigint] NULL,
	[updated_by_user_id] [bigint] NULL,
	[is_active] [bit] NOT NULL,
	[deleted_at_utc] [datetime2](6) NULL,
 CONSTRAINT [PK_branch_service_availability] PRIMARY KEY CLUSTERED 
(
	[id] ASC
)WITH (PAD_INDEX = OFF, STATISTICS_NORECOMPUTE = OFF, IGNORE_DUP_KEY = OFF, ALLOW_ROW_LOCKS = ON, ALLOW_PAGE_LOCKS = ON, OPTIMIZE_FOR_SEQUENTIAL_KEY = OFF) ON [PRIMARY]
) ON [PRIMARY]
GO
/****** Object:  Table [dbo].[branch_service_id_map]    Script Date: 21/11/2026 01:38:05 م ******/
SET ANSI_NULLS ON
GO
SET QUOTED_IDENTIFIER ON
GO
CREATE TABLE [dbo].[branch_service_id_map](
	[old_service_id] [bigint] NOT NULL,
	[branch_id] [bigint] NOT NULL,
	[new_service_id] [bigint] NOT NULL,
	[salon_id] [bigint] NOT NULL,
	[mapped_at_utc] [datetime2](7) NOT NULL,
 CONSTRAINT [PK_branch_service_id_map] PRIMARY KEY CLUSTERED 
(
	[old_service_id] ASC,
	[branch_id] ASC
)WITH (PAD_INDEX = OFF, STATISTICS_NORECOMPUTE = OFF, IGNORE_DUP_KEY = OFF, ALLOW_ROW_LOCKS = ON, ALLOW_PAGE_LOCKS = ON, OPTIMIZE_FOR_SEQUENTIAL_KEY = OFF) ON [PRIMARY],
 CONSTRAINT [UQ_branch_service_id_map_new_service_id] UNIQUE NONCLUSTERED 
(
	[new_service_id] ASC
)WITH (PAD_INDEX = OFF, STATISTICS_NORECOMPUTE = OFF, IGNORE_DUP_KEY = OFF, ALLOW_ROW_LOCKS = ON, ALLOW_PAGE_LOCKS = ON, OPTIMIZE_FOR_SEQUENTIAL_KEY = OFF) ON [PRIMARY]
) ON [PRIMARY]
GO
/****** Object:  Table [dbo].[branch_service_packages]    Script Date: 21/11/2026 01:38:05 م ******/
SET ANSI_NULLS ON
GO
SET QUOTED_IDENTIFIER ON
GO
CREATE TABLE [dbo].[branch_service_packages](
	[id] [bigint] IDENTITY(1,1) NOT NULL,
	[salon_id] [bigint] NOT NULL,
	[branch_id] [bigint] NOT NULL,
	[service_package_id] [bigint] NOT NULL,
	[override_price] [decimal](19, 4) NULL,
	[available_from] [date] NULL,
	[available_to] [date] NULL,
	[created_at_utc] [datetime2](6) NOT NULL,
	[updated_at_utc] [datetime2](6) NULL,
	[version_number] [bigint] NOT NULL,
	[created_by_user_id] [bigint] NULL,
	[updated_by_user_id] [bigint] NULL,
	[is_active] [bit] NOT NULL,
	[deleted_at_utc] [datetime2](6) NULL,
 CONSTRAINT [PK_branch_service_packages] PRIMARY KEY CLUSTERED 
(
	[id] ASC
)WITH (PAD_INDEX = OFF, STATISTICS_NORECOMPUTE = OFF, IGNORE_DUP_KEY = OFF, ALLOW_ROW_LOCKS = ON, ALLOW_PAGE_LOCKS = ON, OPTIMIZE_FOR_SEQUENTIAL_KEY = OFF) ON [PRIMARY]
) ON [PRIMARY]
GO
/****** Object:  Table [dbo].[branch_service_price_overrides]    Script Date: 21/11/2026 01:38:05 م ******/
SET ANSI_NULLS ON
GO
SET QUOTED_IDENTIFIER ON
GO
CREATE TABLE [dbo].[branch_service_price_overrides](
	[id] [bigint] IDENTITY(1,1) NOT NULL,
	[salon_id] [bigint] NOT NULL,
	[branch_id] [bigint] NOT NULL,
	[service_id] [bigint] NOT NULL,
	[price] [decimal](19, 4) NOT NULL,
	[effective_from] [date] NOT NULL,
	[effective_to] [date] NULL,
	[created_at_utc] [datetime2](6) NOT NULL,
	[updated_at_utc] [datetime2](6) NULL,
	[version_number] [bigint] NOT NULL,
	[created_by_user_id] [bigint] NULL,
	[updated_by_user_id] [bigint] NULL,
	[is_active] [bit] NOT NULL,
	[deleted_at_utc] [datetime2](6) NULL,
 CONSTRAINT [PK_branch_service_price_overrides] PRIMARY KEY CLUSTERED 
(
	[id] ASC
)WITH (PAD_INDEX = OFF, STATISTICS_NORECOMPUTE = OFF, IGNORE_DUP_KEY = OFF, ALLOW_ROW_LOCKS = ON, ALLOW_PAGE_LOCKS = ON, OPTIMIZE_FOR_SEQUENTIAL_KEY = OFF) ON [PRIMARY]
) ON [PRIMARY]
GO
/****** Object:  Table [dbo].[branch_setting_values]    Script Date: 21/11/2026 01:38:05 م ******/
SET ANSI_NULLS ON
GO
SET QUOTED_IDENTIFIER ON
GO
CREATE TABLE [dbo].[branch_setting_values](
	[id] [bigint] IDENTITY(1,1) NOT NULL,
	[branch_id] [bigint] NOT NULL,
	[setting_definition_id] [bigint] NOT NULL,
	[value_json] [nvarchar](max) NOT NULL,
	[created_at_utc] [datetime2](6) NOT NULL,
	[updated_at_utc] [datetime2](6) NULL,
	[version_number] [bigint] NOT NULL,
	[created_by_user_id] [bigint] NULL,
	[updated_by_user_id] [bigint] NULL,
 CONSTRAINT [PK_branch_setting_values] PRIMARY KEY CLUSTERED 
(
	[id] ASC
)WITH (PAD_INDEX = OFF, STATISTICS_NORECOMPUTE = OFF, IGNORE_DUP_KEY = OFF, ALLOW_ROW_LOCKS = ON, ALLOW_PAGE_LOCKS = ON, OPTIMIZE_FOR_SEQUENTIAL_KEY = OFF) ON [PRIMARY]
) ON [PRIMARY] TEXTIMAGE_ON [PRIMARY]
GO
/****** Object:  Table [dbo].[branch_settings]    Script Date: 21/11/2026 01:38:05 م ******/
SET ANSI_NULLS ON
GO
SET QUOTED_IDENTIFIER ON
GO
CREATE TABLE [dbo].[branch_settings](
	[id] [bigint] IDENTITY(1,1) NOT NULL,
	[branch_id] [bigint] NOT NULL,
	[currency_code] [nvarchar](3) NULL,
	[currency_symbol] [nvarchar](12) NULL,
	[currency_decimal_digits] [int] NULL,
	[time_zone_id] [nvarchar](100) NULL,
	[date_format] [nvarchar](40) NULL,
	[time_format] [nvarchar](40) NULL,
	[invoice_rounding_mode] [nvarchar](30) NULL,
	[invoice_rounding_decimal_digits] [int] NULL,
	[is_tax_enabled] [bit] NULL,
	[prices_include_tax] [bit] NULL,
	[created_at_utc] [datetime2](6) NOT NULL,
	[updated_at_utc] [datetime2](6) NULL,
	[version_number] [bigint] NOT NULL,
	[created_by_user_id] [bigint] NULL,
	[updated_by_user_id] [bigint] NULL,
 CONSTRAINT [PK_branch_settings] PRIMARY KEY CLUSTERED 
(
	[id] ASC
)WITH (PAD_INDEX = OFF, STATISTICS_NORECOMPUTE = OFF, IGNORE_DUP_KEY = OFF, ALLOW_ROW_LOCKS = ON, ALLOW_PAGE_LOCKS = ON, OPTIMIZE_FOR_SEQUENTIAL_KEY = OFF) ON [PRIMARY]
) ON [PRIMARY]
GO
/****** Object:  Table [dbo].[branch_stock_balances]    Script Date: 21/11/2026 01:38:05 م ******/
SET ANSI_NULLS ON
GO
SET QUOTED_IDENTIFIER ON
GO
CREATE TABLE [dbo].[branch_stock_balances](
	[id] [bigint] IDENTITY(1,1) NOT NULL,
	[salon_id] [bigint] NOT NULL,
	[branch_id] [bigint] NOT NULL,
	[product_id] [bigint] NOT NULL,
	[quantity_on_hand] [decimal](19, 4) NOT NULL,
	[quantity_reserved] [decimal](19, 4) NOT NULL,
	[average_cost] [decimal](19, 4) NOT NULL,
	[last_movement_at_utc] [datetime2](6) NULL,
	[created_at_utc] [datetime2](6) NOT NULL,
	[updated_at_utc] [datetime2](6) NULL,
	[version_number] [bigint] NOT NULL,
	[created_by_user_id] [bigint] NULL,
	[updated_by_user_id] [bigint] NULL,
 CONSTRAINT [PK_branch_stock_balances] PRIMARY KEY CLUSTERED 
(
	[id] ASC
)WITH (PAD_INDEX = OFF, STATISTICS_NORECOMPUTE = OFF, IGNORE_DUP_KEY = OFF, ALLOW_ROW_LOCKS = ON, ALLOW_PAGE_LOCKS = ON, OPTIMIZE_FOR_SEQUENTIAL_KEY = OFF) ON [PRIMARY]
) ON [PRIMARY]
GO
/****** Object:  Table [dbo].[branches]    Script Date: 21/11/2026 01:38:05 م ******/
SET ANSI_NULLS ON
GO
SET QUOTED_IDENTIFIER ON
GO
CREATE TABLE [dbo].[branches](
	[id] [bigint] IDENTITY(1,1) NOT NULL,
	[salon_id] [bigint] NOT NULL,
	[code] [nvarchar](50) NOT NULL,
	[name] [nvarchar](160) NOT NULL,
	[cover_image_url] [nvarchar](500) NULL,
	[gallery_image_urls_json] [nvarchar](4000) NULL,
	[phone] [nvarchar](30) NULL,
	[email] [nvarchar](254) NULL,
	[address_line1] [nvarchar](250) NULL,
	[address_line2] [nvarchar](250) NULL,
	[locality] [nvarchar](120) NULL,
	[administrative_area] [nvarchar](120) NULL,
	[postal_code] [nvarchar](20) NULL,
	[country_code] [nvarchar](2) NULL,
	[time_zone_id] [nvarchar](100) NOT NULL,
	[created_at_utc] [datetime2](6) NOT NULL,
	[updated_at_utc] [datetime2](6) NULL,
	[version_number] [bigint] NOT NULL,
	[created_by_user_id] [bigint] NULL,
	[updated_by_user_id] [bigint] NULL,
	[is_active] [bit] NOT NULL,
	[deleted_at_utc] [datetime2](6) NULL,
	[pos_no] [int] NOT NULL,
 CONSTRAINT [PK_branches] PRIMARY KEY CLUSTERED 
(
	[id] ASC
)WITH (PAD_INDEX = OFF, STATISTICS_NORECOMPUTE = OFF, IGNORE_DUP_KEY = OFF, ALLOW_ROW_LOCKS = ON, ALLOW_PAGE_LOCKS = ON, OPTIMIZE_FOR_SEQUENTIAL_KEY = OFF) ON [PRIMARY],
 CONSTRAINT [AK_branches_id_salon_id] UNIQUE NONCLUSTERED 
(
	[id] ASC,
	[salon_id] ASC
)WITH (PAD_INDEX = OFF, STATISTICS_NORECOMPUTE = OFF, IGNORE_DUP_KEY = OFF, ALLOW_ROW_LOCKS = ON, ALLOW_PAGE_LOCKS = ON, OPTIMIZE_FOR_SEQUENTIAL_KEY = OFF) ON [PRIMARY]
) ON [PRIMARY]
GO
/****** Object:  Table [dbo].[cash_register_sessions]    Script Date: 21/11/2026 01:38:05 م ******/
SET ANSI_NULLS ON
GO
SET QUOTED_IDENTIFIER ON
GO
CREATE TABLE [dbo].[cash_register_sessions](
	[id] [bigint] IDENTITY(1,1) NOT NULL,
	[salon_id] [bigint] NOT NULL,
	[branch_id] [bigint] NOT NULL,
	[cashier_user_id] [bigint] NOT NULL,
	[business_date] [date] NOT NULL,
	[opened_at_utc] [datetime2](6) NOT NULL,
	[opening_float_amount] [decimal](19, 4) NOT NULL,
	[status] [nvarchar](20) NOT NULL,
	[closed_at_utc] [datetime2](6) NULL,
	[cash_received_amount] [decimal](19, 4) NULL,
	[cash_change_amount] [decimal](19, 4) NULL,
	[cash_refund_amount] [decimal](19, 4) NULL,
	[expected_cash_amount] [decimal](19, 4) NULL,
	[declared_cash_amount] [decimal](19, 4) NULL,
	[variance_amount] [decimal](19, 4) NULL,
	[approval_status] [nvarchar](20) NOT NULL,
	[approved_by_user_id] [bigint] NULL,
	[approved_at_utc] [datetime2](6) NULL,
	[approval_reason] [nvarchar](500) NULL,
	[created_at_utc] [datetime2](6) NOT NULL,
	[updated_at_utc] [datetime2](6) NULL,
	[version_number] [bigint] NOT NULL,
	[created_by_user_id] [bigint] NULL,
	[updated_by_user_id] [bigint] NULL,
 CONSTRAINT [PK_cash_register_sessions] PRIMARY KEY CLUSTERED 
(
	[id] ASC
)WITH (PAD_INDEX = OFF, STATISTICS_NORECOMPUTE = OFF, IGNORE_DUP_KEY = OFF, ALLOW_ROW_LOCKS = ON, ALLOW_PAGE_LOCKS = ON, OPTIMIZE_FOR_SEQUENTIAL_KEY = OFF) ON [PRIMARY]
) ON [PRIMARY]
GO
/****** Object:  Table [dbo].[commission_rules]    Script Date: 21/11/2026 01:38:05 م ******/
SET ANSI_NULLS ON
GO
SET QUOTED_IDENTIFIER ON
GO
CREATE TABLE [dbo].[commission_rules](
	[id] [bigint] IDENTITY(1,1) NOT NULL,
	[salon_id] [bigint] NOT NULL,
	[branch_id] [bigint] NULL,
	[employee_id] [bigint] NULL,
	[service_id] [bigint] NULL,
	[product_id] [bigint] NULL,
	[code] [nvarchar](50) NOT NULL,
	[name] [nvarchar](160) NOT NULL,
	[applies_to] [nvarchar](30) NOT NULL,
	[calculation_method] [nvarchar](30) NOT NULL,
	[basis] [nvarchar](30) NOT NULL,
	[value] [decimal](19, 4) NOT NULL,
	[effective_from] [date] NOT NULL,
	[effective_to] [date] NULL,
	[priority] [int] NOT NULL,
	[created_at_utc] [datetime2](6) NOT NULL,
	[updated_at_utc] [datetime2](6) NULL,
	[version_number] [bigint] NOT NULL,
	[created_by_user_id] [bigint] NULL,
	[updated_by_user_id] [bigint] NULL,
	[is_active] [bit] NOT NULL,
	[deleted_at_utc] [datetime2](6) NULL,
 CONSTRAINT [PK_commission_rules] PRIMARY KEY CLUSTERED 
(
	[id] ASC
)WITH (PAD_INDEX = OFF, STATISTICS_NORECOMPUTE = OFF, IGNORE_DUP_KEY = OFF, ALLOW_ROW_LOCKS = ON, ALLOW_PAGE_LOCKS = ON, OPTIMIZE_FOR_SEQUENTIAL_KEY = OFF) ON [PRIMARY],
 CONSTRAINT [AK_commission_rules_id_salon_id] UNIQUE NONCLUSTERED 
(
	[id] ASC,
	[salon_id] ASC
)WITH (PAD_INDEX = OFF, STATISTICS_NORECOMPUTE = OFF, IGNORE_DUP_KEY = OFF, ALLOW_ROW_LOCKS = ON, ALLOW_PAGE_LOCKS = ON, OPTIMIZE_FOR_SEQUENTIAL_KEY = OFF) ON [PRIMARY]
) ON [PRIMARY]
GO
/****** Object:  Table [dbo].[country_profiles]    Script Date: 21/11/2026 01:38:05 م ******/
SET ANSI_NULLS ON
GO
SET QUOTED_IDENTIFIER ON
GO
CREATE TABLE [dbo].[country_profiles](
	[id] [bigint] IDENTITY(1,1) NOT NULL,
	[country_code] [nvarchar](2) NOT NULL,
	[country_name] [nvarchar](120) NOT NULL,
	[default_currency_code] [nvarchar](3) NOT NULL,
	[default_currency_symbol] [nvarchar](12) NOT NULL,
	[default_currency_decimal_digits] [int] NOT NULL,
	[default_time_zone_id] [nvarchar](100) NOT NULL,
	[default_language_code] [nvarchar](10) NOT NULL,
	[phone_country_code] [nvarchar](8) NOT NULL,
	[phone_min_length] [int] NULL,
	[phone_max_length] [int] NULL,
	[date_format] [nvarchar](40) NOT NULL,
	[time_format] [nvarchar](40) NOT NULL,
	[week_start_day] [int] NOT NULL,
	[fiscal_year_start_month] [int] NOT NULL,
	[fiscal_year_start_day] [int] NOT NULL,
	[default_tax_system_code] [nvarchar](40) NULL,
	[created_at_utc] [datetime2](6) NOT NULL,
	[updated_at_utc] [datetime2](6) NULL,
	[version_number] [bigint] NOT NULL,
	[created_by_user_id] [bigint] NULL,
	[updated_by_user_id] [bigint] NULL,
	[is_active] [bit] NOT NULL,
	[deleted_at_utc] [datetime2](6) NULL,
 CONSTRAINT [PK_country_profiles] PRIMARY KEY CLUSTERED 
(
	[id] ASC
)WITH (PAD_INDEX = OFF, STATISTICS_NORECOMPUTE = OFF, IGNORE_DUP_KEY = OFF, ALLOW_ROW_LOCKS = ON, ALLOW_PAGE_LOCKS = ON, OPTIMIZE_FOR_SEQUENTIAL_KEY = OFF) ON [PRIMARY]
) ON [PRIMARY]
GO
/****** Object:  Table [dbo].[customer_activations]    Script Date: 21/11/2026 01:38:05 م ******/
SET ANSI_NULLS ON
GO
SET QUOTED_IDENTIFIER ON
GO
CREATE TABLE [dbo].[customer_activations](
	[id] [bigint] IDENTITY(1,1) NOT NULL,
	[salon_id] [bigint] NOT NULL,
	[customer_id] [bigint] NOT NULL,
	[default_branch_id] [bigint] NOT NULL,
	[token_hash] [nvarchar](64) NOT NULL,
	[expires_at_utc] [datetime2](6) NOT NULL,
	[redeemed_at_utc] [datetime2](6) NULL,
	[revoked_at_utc] [datetime2](6) NULL,
	[created_at_utc] [datetime2](6) NOT NULL,
	[updated_at_utc] [datetime2](6) NULL,
	[version_number] [bigint] NOT NULL,
	[created_by_user_id] [bigint] NULL,
	[updated_by_user_id] [bigint] NULL,
 CONSTRAINT [PK_customer_activations] PRIMARY KEY CLUSTERED 
(
	[id] ASC
)WITH (PAD_INDEX = OFF, STATISTICS_NORECOMPUTE = OFF, IGNORE_DUP_KEY = OFF, ALLOW_ROW_LOCKS = ON, ALLOW_PAGE_LOCKS = ON, OPTIMIZE_FOR_SEQUENTIAL_KEY = OFF) ON [PRIMARY]
) ON [PRIMARY]
GO
/****** Object:  Table [dbo].[customer_appointment_reviews]    Script Date: 21/11/2026 01:38:05 م ******/
SET ANSI_NULLS ON
GO
SET QUOTED_IDENTIFIER ON
GO
CREATE TABLE [dbo].[customer_appointment_reviews](
	[id] [bigint] IDENTITY(1,1) NOT NULL,
	[salon_id] [bigint] NOT NULL,
	[customer_id] [bigint] NOT NULL,
	[appointment_id] [bigint] NOT NULL,
	[rating] [int] NOT NULL,
	[comment] [nvarchar](2000) NULL,
	[created_at_utc] [datetime2](6) NOT NULL,
	[updated_at_utc] [datetime2](6) NULL,
	[version_number] [bigint] NOT NULL,
	[created_by_user_id] [bigint] NULL,
	[updated_by_user_id] [bigint] NULL,
 CONSTRAINT [PK_customer_appointment_reviews] PRIMARY KEY CLUSTERED 
(
	[id] ASC
)WITH (PAD_INDEX = OFF, STATISTICS_NORECOMPUTE = OFF, IGNORE_DUP_KEY = OFF, ALLOW_ROW_LOCKS = ON, ALLOW_PAGE_LOCKS = ON, OPTIMIZE_FOR_SEQUENTIAL_KEY = OFF) ON [PRIMARY]
) ON [PRIMARY]
GO
/****** Object:  Table [dbo].[customer_device_registrations]    Script Date: 21/11/2026 01:38:05 م ******/
SET ANSI_NULLS ON
GO
SET QUOTED_IDENTIFIER ON
GO
CREATE TABLE [dbo].[customer_device_registrations](
	[id] [bigint] IDENTITY(1,1) NOT NULL,
	[salon_id] [bigint] NOT NULL,
	[customer_id] [bigint] NOT NULL,
	[installation_id] [nvarchar](160) NOT NULL,
	[platform] [nvarchar](30) NOT NULL,
	[push_token] [nvarchar](500) NOT NULL,
	[app_version] [nvarchar](50) NULL,
	[last_seen_at_utc] [datetime2](6) NOT NULL,
	[created_at_utc] [datetime2](6) NOT NULL,
	[updated_at_utc] [datetime2](6) NULL,
	[version_number] [bigint] NOT NULL,
	[created_by_user_id] [bigint] NULL,
	[updated_by_user_id] [bigint] NULL,
	[is_active] [bit] NOT NULL,
	[deleted_at_utc] [datetime2](6) NULL,
 CONSTRAINT [PK_customer_device_registrations] PRIMARY KEY CLUSTERED 
(
	[id] ASC
)WITH (PAD_INDEX = OFF, STATISTICS_NORECOMPUTE = OFF, IGNORE_DUP_KEY = OFF, ALLOW_ROW_LOCKS = ON, ALLOW_PAGE_LOCKS = ON, OPTIMIZE_FOR_SEQUENTIAL_KEY = OFF) ON [PRIMARY]
) ON [PRIMARY]
GO
/****** Object:  Table [dbo].[customer_favourites]    Script Date: 21/11/2026 01:38:05 م ******/
SET ANSI_NULLS ON
GO
SET QUOTED_IDENTIFIER ON
GO
CREATE TABLE [dbo].[customer_favourites](
	[id] [bigint] IDENTITY(1,1) NOT NULL,
	[salon_id] [bigint] NOT NULL,
	[customer_id] [bigint] NOT NULL,
	[target_type] [nvarchar](20) NOT NULL,
	[target_id] [bigint] NOT NULL,
	[created_at_utc] [datetime2](6) NOT NULL,
	[updated_at_utc] [datetime2](6) NULL,
	[version_number] [bigint] NOT NULL,
	[created_by_user_id] [bigint] NULL,
	[updated_by_user_id] [bigint] NULL,
 CONSTRAINT [PK_customer_favourites] PRIMARY KEY CLUSTERED 
(
	[id] ASC
)WITH (PAD_INDEX = OFF, STATISTICS_NORECOMPUTE = OFF, IGNORE_DUP_KEY = OFF, ALLOW_ROW_LOCKS = ON, ALLOW_PAGE_LOCKS = ON, OPTIMIZE_FOR_SEQUENTIAL_KEY = OFF) ON [PRIMARY]
) ON [PRIMARY]
GO
/****** Object:  Table [dbo].[customer_notifications]    Script Date: 21/11/2026 01:38:05 م ******/
SET ANSI_NULLS ON
GO
SET QUOTED_IDENTIFIER ON
GO
CREATE TABLE [dbo].[customer_notifications](
	[id] [bigint] IDENTITY(1,1) NOT NULL,
	[salon_id] [bigint] NOT NULL,
	[customer_id] [bigint] NOT NULL,
	[type] [nvarchar](50) NOT NULL,
	[title] [nvarchar](200) NOT NULL,
	[message] [nvarchar](1000) NOT NULL,
	[action_type] [nvarchar](50) NULL,
	[action_reference_id] [nvarchar](100) NULL,
	[occurred_at_utc] [datetime2](6) NOT NULL,
	[read_at_utc] [datetime2](6) NULL,
	[created_at_utc] [datetime2](6) NOT NULL,
	[updated_at_utc] [datetime2](6) NULL,
	[version_number] [bigint] NOT NULL,
	[created_by_user_id] [bigint] NULL,
	[updated_by_user_id] [bigint] NULL,
 CONSTRAINT [PK_customer_notifications] PRIMARY KEY CLUSTERED 
(
	[id] ASC
)WITH (PAD_INDEX = OFF, STATISTICS_NORECOMPUTE = OFF, IGNORE_DUP_KEY = OFF, ALLOW_ROW_LOCKS = ON, ALLOW_PAGE_LOCKS = ON, OPTIMIZE_FOR_SEQUENTIAL_KEY = OFF) ON [PRIMARY]
) ON [PRIMARY]
GO
/****** Object:  Table [dbo].[customer_offer_branches]    Script Date: 21/11/2026 01:38:05 م ******/
SET ANSI_NULLS ON
GO
SET QUOTED_IDENTIFIER ON
GO
CREATE TABLE [dbo].[customer_offer_branches](
	[id] [bigint] IDENTITY(1,1) NOT NULL,
	[salon_id] [bigint] NOT NULL,
	[offer_id] [bigint] NOT NULL,
	[branch_id] [bigint] NOT NULL,
	[created_at_utc] [datetime2](6) NOT NULL,
	[updated_at_utc] [datetime2](6) NULL,
	[version_number] [bigint] NOT NULL,
	[created_by_user_id] [bigint] NULL,
	[updated_by_user_id] [bigint] NULL,
 CONSTRAINT [PK_customer_offer_branches] PRIMARY KEY CLUSTERED 
(
	[id] ASC
)WITH (PAD_INDEX = OFF, STATISTICS_NORECOMPUTE = OFF, IGNORE_DUP_KEY = OFF, ALLOW_ROW_LOCKS = ON, ALLOW_PAGE_LOCKS = ON, OPTIMIZE_FOR_SEQUENTIAL_KEY = OFF) ON [PRIMARY]
) ON [PRIMARY]
GO
/****** Object:  Table [dbo].[customer_offer_redemptions]    Script Date: 21/11/2026 01:38:05 م ******/
SET ANSI_NULLS ON
GO
SET QUOTED_IDENTIFIER ON
GO
CREATE TABLE [dbo].[customer_offer_redemptions](
	[id] [bigint] IDENTITY(1,1) NOT NULL,
	[salon_id] [bigint] NOT NULL,
	[offer_id] [bigint] NOT NULL,
	[customer_id] [bigint] NOT NULL,
	[branch_id] [bigint] NOT NULL,
	[appointment_id] [bigint] NULL,
	[invoice_id] [bigint] NULL,
	[eligible_subtotal_snapshot] [decimal](18, 3) NOT NULL,
	[discount_amount_snapshot] [decimal](18, 3) NOT NULL,
	[redeemed_at_utc] [datetime2](6) NOT NULL,
	[created_at_utc] [datetime2](6) NOT NULL,
	[updated_at_utc] [datetime2](6) NULL,
	[version_number] [bigint] NOT NULL,
	[created_by_user_id] [bigint] NULL,
	[updated_by_user_id] [bigint] NULL,
 CONSTRAINT [PK_customer_offer_redemptions] PRIMARY KEY CLUSTERED 
(
	[id] ASC
)WITH (PAD_INDEX = OFF, STATISTICS_NORECOMPUTE = OFF, IGNORE_DUP_KEY = OFF, ALLOW_ROW_LOCKS = ON, ALLOW_PAGE_LOCKS = ON, OPTIMIZE_FOR_SEQUENTIAL_KEY = OFF) ON [PRIMARY]
) ON [PRIMARY]
GO
/****** Object:  Table [dbo].[customer_offer_services]    Script Date: 21/11/2026 01:38:05 م ******/
SET ANSI_NULLS ON
GO
SET QUOTED_IDENTIFIER ON
GO
CREATE TABLE [dbo].[customer_offer_services](
	[id] [bigint] IDENTITY(1,1) NOT NULL,
	[salon_id] [bigint] NOT NULL,
	[offer_id] [bigint] NOT NULL,
	[service_id] [bigint] NOT NULL,
	[created_at_utc] [datetime2](6) NOT NULL,
	[updated_at_utc] [datetime2](6) NULL,
	[version_number] [bigint] NOT NULL,
	[created_by_user_id] [bigint] NULL,
	[updated_by_user_id] [bigint] NULL,
 CONSTRAINT [PK_customer_offer_services] PRIMARY KEY CLUSTERED 
(
	[id] ASC
)WITH (PAD_INDEX = OFF, STATISTICS_NORECOMPUTE = OFF, IGNORE_DUP_KEY = OFF, ALLOW_ROW_LOCKS = ON, ALLOW_PAGE_LOCKS = ON, OPTIMIZE_FOR_SEQUENTIAL_KEY = OFF) ON [PRIMARY]
) ON [PRIMARY]
GO
/****** Object:  Table [dbo].[customer_offers]    Script Date: 21/11/2026 01:38:05 م ******/
SET ANSI_NULLS ON
GO
SET QUOTED_IDENTIFIER ON
GO
CREATE TABLE [dbo].[customer_offers](
	[id] [bigint] IDENTITY(1,1) NOT NULL,
	[salon_id] [bigint] NOT NULL,
	[code] [nvarchar](50) NOT NULL,
	[name_english] [nvarchar](200) NOT NULL,
	[name_arabic] [nvarchar](200) NOT NULL,
	[description_english] [nvarchar](1000) NULL,
	[description_arabic] [nvarchar](1000) NULL,
	[discount_type] [nvarchar](20) NOT NULL,
	[discount_value] [decimal](18, 3) NOT NULL,
	[maximum_discount] [decimal](18, 3) NULL,
	[minimum_spend] [decimal](18, 3) NOT NULL,
	[starts_at_utc] [datetime2](6) NOT NULL,
	[ends_at_utc] [datetime2](6) NOT NULL,
	[first_booking_only] [bit] NOT NULL,
	[maximum_uses_per_customer] [int] NULL,
	[created_at_utc] [datetime2](6) NOT NULL,
	[updated_at_utc] [datetime2](6) NULL,
	[version_number] [bigint] NOT NULL,
	[created_by_user_id] [bigint] NULL,
	[updated_by_user_id] [bigint] NULL,
	[is_active] [bit] NOT NULL,
	[deleted_at_utc] [datetime2](6) NULL,
 CONSTRAINT [PK_customer_offers] PRIMARY KEY CLUSTERED 
(
	[id] ASC
)WITH (PAD_INDEX = OFF, STATISTICS_NORECOMPUTE = OFF, IGNORE_DUP_KEY = OFF, ALLOW_ROW_LOCKS = ON, ALLOW_PAGE_LOCKS = ON, OPTIMIZE_FOR_SEQUENTIAL_KEY = OFF) ON [PRIMARY]
) ON [PRIMARY]
GO
/****** Object:  Table [dbo].[customer_package_balances]    Script Date: 21/11/2026 01:38:05 م ******/
SET ANSI_NULLS ON
GO
SET QUOTED_IDENTIFIER ON
GO
CREATE TABLE [dbo].[customer_package_balances](
	[id] [bigint] IDENTITY(1,1) NOT NULL,
	[salon_id] [bigint] NOT NULL,
	[customer_package_id] [bigint] NOT NULL,
	[service_package_item_id] [bigint] NOT NULL,
	[service_id] [bigint] NOT NULL,
	[allowed_quantity_snapshot] [decimal](19, 4) NOT NULL,
	[consumed_quantity] [decimal](19, 4) NOT NULL,
	[expired_quantity] [decimal](19, 4) NOT NULL,
	[cancelled_quantity] [decimal](19, 4) NOT NULL,
	[remaining_quantity] [decimal](19, 4) NOT NULL,
	[last_transaction_at_utc] [datetime2](6) NULL,
	[created_at_utc] [datetime2](6) NOT NULL,
	[updated_at_utc] [datetime2](6) NULL,
	[version_number] [bigint] NOT NULL,
	[created_by_user_id] [bigint] NULL,
	[updated_by_user_id] [bigint] NULL,
 CONSTRAINT [PK_customer_package_balances] PRIMARY KEY CLUSTERED 
(
	[id] ASC
)WITH (PAD_INDEX = OFF, STATISTICS_NORECOMPUTE = OFF, IGNORE_DUP_KEY = OFF, ALLOW_ROW_LOCKS = ON, ALLOW_PAGE_LOCKS = ON, OPTIMIZE_FOR_SEQUENTIAL_KEY = OFF) ON [PRIMARY],
 CONSTRAINT [AK_customer_package_balances_id_salon_id_customer_package_id] UNIQUE NONCLUSTERED 
(
	[id] ASC,
	[salon_id] ASC,
	[customer_package_id] ASC
)WITH (PAD_INDEX = OFF, STATISTICS_NORECOMPUTE = OFF, IGNORE_DUP_KEY = OFF, ALLOW_ROW_LOCKS = ON, ALLOW_PAGE_LOCKS = ON, OPTIMIZE_FOR_SEQUENTIAL_KEY = OFF) ON [PRIMARY]
) ON [PRIMARY]
GO
/****** Object:  Table [dbo].[customer_package_usage_transactions]    Script Date: 21/11/2026 01:38:05 م ******/
SET ANSI_NULLS ON
GO
SET QUOTED_IDENTIFIER ON
GO
CREATE TABLE [dbo].[customer_package_usage_transactions](
	[id] [bigint] IDENTITY(1,1) NOT NULL,
	[salon_id] [bigint] NOT NULL,
	[customer_package_id] [bigint] NOT NULL,
	[customer_package_balance_id] [bigint] NOT NULL,
	[branch_id] [bigint] NOT NULL,
	[customer_id] [bigint] NOT NULL,
	[service_id] [bigint] NOT NULL,
	[invoice_id] [bigint] NULL,
	[invoice_line_id] [bigint] NULL,
	[sales_return_id] [bigint] NULL,
	[reverses_transaction_id] [bigint] NULL,
	[transaction_type] [nvarchar](20) NOT NULL,
	[quantity_delta] [decimal](19, 4) NOT NULL,
	[balance_before] [decimal](19, 4) NOT NULL,
	[balance_after] [decimal](19, 4) NOT NULL,
	[idempotency_key] [nvarchar](160) NOT NULL,
	[request_hash] [nvarchar](64) NOT NULL,
	[occurred_at_utc] [datetime2](6) NOT NULL,
	[reason] [nvarchar](1000) NOT NULL,
	[created_at_utc] [datetime2](6) NOT NULL,
	[updated_at_utc] [datetime2](6) NULL,
	[version_number] [bigint] NOT NULL,
	[created_by_user_id] [bigint] NULL,
	[updated_by_user_id] [bigint] NULL,
 CONSTRAINT [PK_customer_package_usage_transactions] PRIMARY KEY CLUSTERED 
(
	[id] ASC
)WITH (PAD_INDEX = OFF, STATISTICS_NORECOMPUTE = OFF, IGNORE_DUP_KEY = OFF, ALLOW_ROW_LOCKS = ON, ALLOW_PAGE_LOCKS = ON, OPTIMIZE_FOR_SEQUENTIAL_KEY = OFF) ON [PRIMARY],
 CONSTRAINT [AK_customer_package_usage_transactions_id_salon_id_customer_package_id] UNIQUE NONCLUSTERED 
(
	[id] ASC,
	[salon_id] ASC,
	[customer_package_id] ASC
)WITH (PAD_INDEX = OFF, STATISTICS_NORECOMPUTE = OFF, IGNORE_DUP_KEY = OFF, ALLOW_ROW_LOCKS = ON, ALLOW_PAGE_LOCKS = ON, OPTIMIZE_FOR_SEQUENTIAL_KEY = OFF) ON [PRIMARY]
) ON [PRIMARY]
GO
/****** Object:  Table [dbo].[customer_packages]    Script Date: 21/11/2026 01:38:05 م ******/
SET ANSI_NULLS ON
GO
SET QUOTED_IDENTIFIER ON
GO
CREATE TABLE [dbo].[customer_packages](
	[id] [bigint] IDENTITY(1,1) NOT NULL,
	[salon_id] [bigint] NOT NULL,
	[customer_id] [bigint] NOT NULL,
	[service_package_id] [bigint] NOT NULL,
	[purchase_branch_id] [bigint] NOT NULL,
	[purchase_invoice_id] [bigint] NOT NULL,
	[purchase_invoice_line_id] [bigint] NOT NULL,
	[package_code_snapshot] [nvarchar](50) NOT NULL,
	[package_name_english_snapshot] [nvarchar](160) NOT NULL,
	[package_name_arabic_snapshot] [nvarchar](160) NOT NULL,
	[package_price_snapshot] [decimal](19, 4) NOT NULL,
	[purchased_price] [decimal](19, 4) NOT NULL,
	[validity_days_snapshot] [int] NOT NULL,
	[purchase_date] [date] NOT NULL,
	[start_date] [date] NOT NULL,
	[expiry_date] [date] NOT NULL,
	[status] [nvarchar](20) NOT NULL,
	[cancelled_at_utc] [datetime2](6) NULL,
	[cancellation_reason] [nvarchar](1000) NULL,
	[created_at_utc] [datetime2](6) NOT NULL,
	[updated_at_utc] [datetime2](6) NULL,
	[version_number] [bigint] NOT NULL,
	[created_by_user_id] [bigint] NULL,
	[updated_by_user_id] [bigint] NULL,
 CONSTRAINT [PK_customer_packages] PRIMARY KEY CLUSTERED 
(
	[id] ASC
)WITH (PAD_INDEX = OFF, STATISTICS_NORECOMPUTE = OFF, IGNORE_DUP_KEY = OFF, ALLOW_ROW_LOCKS = ON, ALLOW_PAGE_LOCKS = ON, OPTIMIZE_FOR_SEQUENTIAL_KEY = OFF) ON [PRIMARY],
 CONSTRAINT [AK_customer_packages_id_salon_id] UNIQUE NONCLUSTERED 
(
	[id] ASC,
	[salon_id] ASC
)WITH (PAD_INDEX = OFF, STATISTICS_NORECOMPUTE = OFF, IGNORE_DUP_KEY = OFF, ALLOW_ROW_LOCKS = ON, ALLOW_PAGE_LOCKS = ON, OPTIMIZE_FOR_SEQUENTIAL_KEY = OFF) ON [PRIMARY]
) ON [PRIMARY]
GO
/****** Object:  Table [dbo].[customer_password_reset_challenges]    Script Date: 21/11/2026 01:38:05 م ******/
SET ANSI_NULLS ON
GO
SET QUOTED_IDENTIFIER ON
GO
CREATE TABLE [dbo].[customer_password_reset_challenges](
	[id] [bigint] IDENTITY(1,1) NOT NULL,
	[salon_id] [bigint] NOT NULL,
	[user_id] [bigint] NOT NULL,
	[login_normalized] [nvarchar](255) NOT NULL,
	[code_hash] [nvarchar](64) NOT NULL,
	[failed_attempt_count] [int] NOT NULL,
	[expires_at_utc] [datetime2](6) NOT NULL,
	[verified_at_utc] [datetime2](6) NULL,
	[reset_token_hash] [nvarchar](64) NULL,
	[consumed_at_utc] [datetime2](6) NULL,
	[revoked_at_utc] [datetime2](6) NULL,
	[created_at_utc] [datetime2](6) NOT NULL,
	[updated_at_utc] [datetime2](6) NULL,
	[version_number] [bigint] NOT NULL,
	[created_by_user_id] [bigint] NULL,
	[updated_by_user_id] [bigint] NULL,
 CONSTRAINT [PK_customer_password_reset_challenges] PRIMARY KEY CLUSTERED 
(
	[id] ASC
)WITH (PAD_INDEX = OFF, STATISTICS_NORECOMPUTE = OFF, IGNORE_DUP_KEY = OFF, ALLOW_ROW_LOCKS = ON, ALLOW_PAGE_LOCKS = ON, OPTIMIZE_FOR_SEQUENTIAL_KEY = OFF) ON [PRIMARY]
) ON [PRIMARY]
GO
/****** Object:  Table [dbo].[customer_signup_challenges]    Script Date: 21/11/2026 01:38:05 م ******/
SET ANSI_NULLS ON
GO
SET QUOTED_IDENTIFIER ON
GO
CREATE TABLE [dbo].[customer_signup_challenges](
	[id] [bigint] IDENTITY(1,1) NOT NULL,
	[salon_id] [bigint] NOT NULL,
	[default_branch_id] [bigint] NOT NULL,
	[mobile_normalized] [nvarchar](30) NOT NULL,
	[code_hash] [nvarchar](64) NOT NULL,
	[failed_attempt_count] [int] NOT NULL,
	[expires_at_utc] [datetime2](6) NOT NULL,
	[verified_at_utc] [datetime2](6) NULL,
	[registration_token_hash] [nvarchar](64) NULL,
	[consumed_at_utc] [datetime2](6) NULL,
	[revoked_at_utc] [datetime2](6) NULL,
	[created_at_utc] [datetime2](6) NOT NULL,
	[updated_at_utc] [datetime2](6) NULL,
	[version_number] [bigint] NOT NULL,
	[created_by_user_id] [bigint] NULL,
	[updated_by_user_id] [bigint] NULL,
 CONSTRAINT [PK_customer_signup_challenges] PRIMARY KEY CLUSTERED 
(
	[id] ASC
)WITH (PAD_INDEX = OFF, STATISTICS_NORECOMPUTE = OFF, IGNORE_DUP_KEY = OFF, ALLOW_ROW_LOCKS = ON, ALLOW_PAGE_LOCKS = ON, OPTIMIZE_FOR_SEQUENTIAL_KEY = OFF) ON [PRIMARY]
) ON [PRIMARY]
GO
/****** Object:  Table [dbo].[customers]    Script Date: 21/11/2026 01:38:05 م ******/
SET ANSI_NULLS ON
GO
SET QUOTED_IDENTIFIER ON
GO
CREATE TABLE [dbo].[customers](
	[id] [bigint] IDENTITY(1,1) NOT NULL,
	[salon_id] [bigint] NOT NULL,
	[code] [nvarchar](50) NOT NULL,
	[full_name] [nvarchar](160) NOT NULL,
	[photo_url] [nvarchar](500) NULL,
	[mobile_normalized] [nvarchar](30) NOT NULL,
	[whats_app_normalized] [nvarchar](30) NULL,
	[email_normalized] [nvarchar](254) NULL,
	[gender] [nvarchar](30) NULL,
	[date_of_birth] [date] NULL,
	[preferred_language_code] [nvarchar](10) NULL,
	[address_line1] [nvarchar](250) NULL,
	[address_line2] [nvarchar](250) NULL,
	[locality] [nvarchar](120) NULL,
	[administrative_area] [nvarchar](120) NULL,
	[postal_code] [nvarchar](30) NULL,
	[notes] [nvarchar](2000) NULL,
	[last_visit_at_utc] [datetime2](6) NULL,
	[created_at_utc] [datetime2](6) NOT NULL,
	[updated_at_utc] [datetime2](6) NULL,
	[version_number] [bigint] NOT NULL,
	[created_by_user_id] [bigint] NULL,
	[updated_by_user_id] [bigint] NULL,
	[is_active] [bit] NOT NULL,
	[deleted_at_utc] [datetime2](6) NULL,
 CONSTRAINT [PK_customers] PRIMARY KEY CLUSTERED 
(
	[id] ASC
)WITH (PAD_INDEX = OFF, STATISTICS_NORECOMPUTE = OFF, IGNORE_DUP_KEY = OFF, ALLOW_ROW_LOCKS = ON, ALLOW_PAGE_LOCKS = ON, OPTIMIZE_FOR_SEQUENTIAL_KEY = OFF) ON [PRIMARY],
 CONSTRAINT [AK_customers_id_salon_id] UNIQUE NONCLUSTERED 
(
	[id] ASC,
	[salon_id] ASC
)WITH (PAD_INDEX = OFF, STATISTICS_NORECOMPUTE = OFF, IGNORE_DUP_KEY = OFF, ALLOW_ROW_LOCKS = ON, ALLOW_PAGE_LOCKS = ON, OPTIMIZE_FOR_SEQUENTIAL_KEY = OFF) ON [PRIMARY]
) ON [PRIMARY]
GO
/****** Object:  Table [dbo].[document_sequences]    Script Date: 21/11/2026 01:38:05 م ******/
SET ANSI_NULLS ON
GO
SET QUOTED_IDENTIFIER ON
GO
CREATE TABLE [dbo].[document_sequences](
	[id] [bigint] IDENTITY(1,1) NOT NULL,
	[salon_id] [bigint] NOT NULL,
	[branch_id] [bigint] NULL,
	[scope_type] [nvarchar](20) NOT NULL,
	[scope_id] [bigint] NOT NULL,
	[document_type] [nvarchar](50) NOT NULL,
	[prefix] [nvarchar](30) NOT NULL,
	[current_value] [bigint] NOT NULL,
	[reset_policy] [nvarchar](30) NOT NULL,
	[last_reset_date] [date] NULL,
	[created_at_utc] [datetime2](6) NOT NULL,
	[updated_at_utc] [datetime2](6) NULL,
	[version_number] [bigint] NOT NULL,
	[created_by_user_id] [bigint] NULL,
	[updated_by_user_id] [bigint] NULL,
 CONSTRAINT [PK_document_sequences] PRIMARY KEY CLUSTERED 
(
	[id] ASC
)WITH (PAD_INDEX = OFF, STATISTICS_NORECOMPUTE = OFF, IGNORE_DUP_KEY = OFF, ALLOW_ROW_LOCKS = ON, ALLOW_PAGE_LOCKS = ON, OPTIMIZE_FOR_SEQUENTIAL_KEY = OFF) ON [PRIMARY]
) ON [PRIMARY]
GO
/****** Object:  Table [dbo].[employee_availability_rules]    Script Date: 21/11/2026 01:38:05 م ******/
SET ANSI_NULLS ON
GO
SET QUOTED_IDENTIFIER ON
GO
CREATE TABLE [dbo].[employee_availability_rules](
	[id] [bigint] IDENTITY(1,1) NOT NULL,
	[salon_id] [bigint] NOT NULL,
	[employee_id] [bigint] NOT NULL,
	[branch_id] [bigint] NULL,
	[day_of_week] [int] NOT NULL,
	[start_time] [time](7) NOT NULL,
	[end_time] [time](7) NOT NULL,
	[effective_from] [date] NOT NULL,
	[effective_to] [date] NULL,
	[is_available] [bit] NOT NULL,
	[created_at_utc] [datetime2](6) NOT NULL,
	[updated_at_utc] [datetime2](6) NULL,
	[version_number] [bigint] NOT NULL,
	[created_by_user_id] [bigint] NULL,
	[updated_by_user_id] [bigint] NULL,
	[is_active] [bit] NOT NULL,
	[deleted_at_utc] [datetime2](6) NULL,
 CONSTRAINT [PK_employee_availability_rules] PRIMARY KEY CLUSTERED 
(
	[id] ASC
)WITH (PAD_INDEX = OFF, STATISTICS_NORECOMPUTE = OFF, IGNORE_DUP_KEY = OFF, ALLOW_ROW_LOCKS = ON, ALLOW_PAGE_LOCKS = ON, OPTIMIZE_FOR_SEQUENTIAL_KEY = OFF) ON [PRIMARY]
) ON [PRIMARY]
GO
/****** Object:  Table [dbo].[employee_branch_assignments]    Script Date: 21/11/2026 01:38:05 م ******/
SET ANSI_NULLS ON
GO
SET QUOTED_IDENTIFIER ON
GO
CREATE TABLE [dbo].[employee_branch_assignments](
	[id] [bigint] IDENTITY(1,1) NOT NULL,
	[salon_id] [bigint] NOT NULL,
	[employee_id] [bigint] NOT NULL,
	[branch_id] [bigint] NOT NULL,
	[is_primary] [bit] NOT NULL,
	[created_at_utc] [datetime2](6) NOT NULL,
	[updated_at_utc] [datetime2](6) NULL,
	[version_number] [bigint] NOT NULL,
	[created_by_user_id] [bigint] NULL,
	[updated_by_user_id] [bigint] NULL,
	[is_active] [bit] NOT NULL,
	[deleted_at_utc] [datetime2](6) NULL,
 CONSTRAINT [PK_employee_branch_assignments] PRIMARY KEY CLUSTERED 
(
	[id] ASC
)WITH (PAD_INDEX = OFF, STATISTICS_NORECOMPUTE = OFF, IGNORE_DUP_KEY = OFF, ALLOW_ROW_LOCKS = ON, ALLOW_PAGE_LOCKS = ON, OPTIMIZE_FOR_SEQUENTIAL_KEY = OFF) ON [PRIMARY]
) ON [PRIMARY]
GO
/****** Object:  Table [dbo].[employee_commissions]    Script Date: 21/11/2026 01:38:05 م ******/
SET ANSI_NULLS ON
GO
SET QUOTED_IDENTIFIER ON
GO
CREATE TABLE [dbo].[employee_commissions](
	[id] [bigint] IDENTITY(1,1) NOT NULL,
	[salon_id] [bigint] NOT NULL,
	[branch_id] [bigint] NOT NULL,
	[employee_id] [bigint] NOT NULL,
	[invoice_id] [bigint] NOT NULL,
	[invoice_line_id] [bigint] NOT NULL,
	[invoice_line_employee_id] [bigint] NOT NULL,
	[commission_rule_id] [bigint] NULL,
	[reverses_commission_id] [bigint] NULL,
	[local_business_date] [date] NOT NULL,
	[status] [nvarchar](30) NOT NULL,
	[calculation_method_snapshot] [nvarchar](30) NOT NULL,
	[basis_snapshot] [nvarchar](30) NOT NULL,
	[basis_amount] [decimal](19, 4) NOT NULL,
	[rule_value] [decimal](19, 4) NOT NULL,
	[contribution_percentage] [decimal](9, 4) NOT NULL,
	[commission_amount] [decimal](19, 4) NOT NULL,
	[earned_at_utc] [datetime2](6) NOT NULL,
	[reason] [nvarchar](1000) NULL,
	[created_at_utc] [datetime2](6) NOT NULL,
	[updated_at_utc] [datetime2](6) NULL,
	[version_number] [bigint] NOT NULL,
	[created_by_user_id] [bigint] NULL,
	[updated_by_user_id] [bigint] NULL,
 CONSTRAINT [PK_employee_commissions] PRIMARY KEY CLUSTERED 
(
	[id] ASC
)WITH (PAD_INDEX = OFF, STATISTICS_NORECOMPUTE = OFF, IGNORE_DUP_KEY = OFF, ALLOW_ROW_LOCKS = ON, ALLOW_PAGE_LOCKS = ON, OPTIMIZE_FOR_SEQUENTIAL_KEY = OFF) ON [PRIMARY],
 CONSTRAINT [AK_employee_commissions_id_salon_id] UNIQUE NONCLUSTERED 
(
	[id] ASC,
	[salon_id] ASC
)WITH (PAD_INDEX = OFF, STATISTICS_NORECOMPUTE = OFF, IGNORE_DUP_KEY = OFF, ALLOW_ROW_LOCKS = ON, ALLOW_PAGE_LOCKS = ON, OPTIMIZE_FOR_SEQUENTIAL_KEY = OFF) ON [PRIMARY]
) ON [PRIMARY]
GO
/****** Object:  Table [dbo].[employee_shifts]    Script Date: 21/11/2026 01:38:05 م ******/
SET ANSI_NULLS ON
GO
SET QUOTED_IDENTIFIER ON
GO
CREATE TABLE [dbo].[employee_shifts](
	[id] [bigint] IDENTITY(1,1) NOT NULL,
	[salon_id] [bigint] NOT NULL,
	[employee_id] [bigint] NOT NULL,
	[branch_id] [bigint] NOT NULL,
	[shift_date] [date] NOT NULL,
	[start_time] [time](7) NOT NULL,
	[end_time] [time](7) NOT NULL,
	[break_minutes] [int] NOT NULL,
	[created_at_utc] [datetime2](6) NOT NULL,
	[updated_at_utc] [datetime2](6) NULL,
	[version_number] [bigint] NOT NULL,
	[created_by_user_id] [bigint] NULL,
	[updated_by_user_id] [bigint] NULL,
	[is_active] [bit] NOT NULL,
	[deleted_at_utc] [datetime2](6) NULL,
 CONSTRAINT [PK_employee_shifts] PRIMARY KEY CLUSTERED 
(
	[id] ASC
)WITH (PAD_INDEX = OFF, STATISTICS_NORECOMPUTE = OFF, IGNORE_DUP_KEY = OFF, ALLOW_ROW_LOCKS = ON, ALLOW_PAGE_LOCKS = ON, OPTIMIZE_FOR_SEQUENTIAL_KEY = OFF) ON [PRIMARY]
) ON [PRIMARY]
GO
/****** Object:  Table [dbo].[employee_skills]    Script Date: 21/11/2026 01:38:05 م ******/
SET ANSI_NULLS ON
GO
SET QUOTED_IDENTIFIER ON
GO
CREATE TABLE [dbo].[employee_skills](
	[id] [bigint] IDENTITY(1,1) NOT NULL,
	[salon_id] [bigint] NOT NULL,
	[employee_id] [bigint] NOT NULL,
	[service_id] [bigint] NOT NULL,
	[proficiency_level] [int] NOT NULL,
	[custom_duration_minutes] [int] NULL,
	[is_bookable] [bit] NOT NULL,
	[created_at_utc] [datetime2](6) NOT NULL,
	[updated_at_utc] [datetime2](6) NULL,
	[version_number] [bigint] NOT NULL,
	[created_by_user_id] [bigint] NULL,
	[updated_by_user_id] [bigint] NULL,
	[is_active] [bit] NOT NULL,
	[deleted_at_utc] [datetime2](6) NULL,
 CONSTRAINT [PK_employee_skills] PRIMARY KEY CLUSTERED 
(
	[id] ASC
)WITH (PAD_INDEX = OFF, STATISTICS_NORECOMPUTE = OFF, IGNORE_DUP_KEY = OFF, ALLOW_ROW_LOCKS = ON, ALLOW_PAGE_LOCKS = ON, OPTIMIZE_FOR_SEQUENTIAL_KEY = OFF) ON [PRIMARY]
) ON [PRIMARY]
GO
/****** Object:  Table [dbo].[employee_time_off]    Script Date: 21/11/2026 01:38:05 م ******/
SET ANSI_NULLS ON
GO
SET QUOTED_IDENTIFIER ON
GO
CREATE TABLE [dbo].[employee_time_off](
	[id] [bigint] IDENTITY(1,1) NOT NULL,
	[salon_id] [bigint] NOT NULL,
	[employee_id] [bigint] NOT NULL,
	[branch_id] [bigint] NULL,
	[start_date] [date] NOT NULL,
	[end_date] [date] NOT NULL,
	[start_time] [time](7) NULL,
	[end_time] [time](7) NULL,
	[type] [nvarchar](30) NOT NULL,
	[status] [nvarchar](30) NOT NULL,
	[reason] [nvarchar](1000) NOT NULL,
	[approved_by_user_id] [bigint] NULL,
	[approved_at_utc] [datetime2](6) NULL,
	[created_at_utc] [datetime2](6) NOT NULL,
	[updated_at_utc] [datetime2](6) NULL,
	[version_number] [bigint] NOT NULL,
	[created_by_user_id] [bigint] NULL,
	[updated_by_user_id] [bigint] NULL,
	[is_active] [bit] NOT NULL,
	[deleted_at_utc] [datetime2](6) NULL,
 CONSTRAINT [PK_employee_time_off] PRIMARY KEY CLUSTERED 
(
	[id] ASC
)WITH (PAD_INDEX = OFF, STATISTICS_NORECOMPUTE = OFF, IGNORE_DUP_KEY = OFF, ALLOW_ROW_LOCKS = ON, ALLOW_PAGE_LOCKS = ON, OPTIMIZE_FOR_SEQUENTIAL_KEY = OFF) ON [PRIMARY]
) ON [PRIMARY]
GO
/****** Object:  Table [dbo].[employees]    Script Date: 21/11/2026 01:38:05 م ******/
SET ANSI_NULLS ON
GO
SET QUOTED_IDENTIFIER ON
GO
CREATE TABLE [dbo].[employees](
	[id] [bigint] IDENTITY(1,1) NOT NULL,
	[salon_id] [bigint] NOT NULL,
	[code] [nvarchar](50) NOT NULL,
	[name_english] [nvarchar](160) NOT NULL,
	[name_arabic] [nvarchar](160) NOT NULL,
	[photo_url] [nvarchar](500) NULL,
	[mobile_normalized] [nvarchar](30) NULL,
	[email_normalized] [nvarchar](254) NULL,
	[job_title_english] [nvarchar](120) NULL,
	[job_title_arabic] [nvarchar](120) NULL,
	[hire_date] [date] NOT NULL,
	[is_bookable] [bit] NOT NULL,
	[notes] [nvarchar](2000) NULL,
	[created_at_utc] [datetime2](6) NOT NULL,
	[updated_at_utc] [datetime2](6) NULL,
	[version_number] [bigint] NOT NULL,
	[created_by_user_id] [bigint] NULL,
	[updated_by_user_id] [bigint] NULL,
	[is_active] [bit] NOT NULL,
	[deleted_at_utc] [datetime2](6) NULL,
	[target] [int] NOT NULL,
 CONSTRAINT [PK_employees] PRIMARY KEY CLUSTERED 
(
	[id] ASC
)WITH (PAD_INDEX = OFF, STATISTICS_NORECOMPUTE = OFF, IGNORE_DUP_KEY = OFF, ALLOW_ROW_LOCKS = ON, ALLOW_PAGE_LOCKS = ON, OPTIMIZE_FOR_SEQUENTIAL_KEY = OFF) ON [PRIMARY],
 CONSTRAINT [AK_employees_id_salon_id] UNIQUE NONCLUSTERED 
(
	[id] ASC,
	[salon_id] ASC
)WITH (PAD_INDEX = OFF, STATISTICS_NORECOMPUTE = OFF, IGNORE_DUP_KEY = OFF, ALLOW_ROW_LOCKS = ON, ALLOW_PAGE_LOCKS = ON, OPTIMIZE_FOR_SEQUENTIAL_KEY = OFF) ON [PRIMARY]
) ON [PRIMARY]
GO
/****** Object:  Table [dbo].[goods_receipt_lines]    Script Date: 21/11/2026 01:38:05 م ******/
SET ANSI_NULLS ON
GO
SET QUOTED_IDENTIFIER ON
GO
CREATE TABLE [dbo].[goods_receipt_lines](
	[id] [bigint] IDENTITY(1,1) NOT NULL,
	[salon_id] [bigint] NOT NULL,
	[goods_receipt_id] [bigint] NOT NULL,
	[purchase_order_id] [bigint] NOT NULL,
	[purchase_order_line_id] [bigint] NOT NULL,
	[product_id] [bigint] NOT NULL,
	[product_code_snapshot] [nvarchar](50) NOT NULL,
	[product_name_english_snapshot] [nvarchar](160) NOT NULL,
	[product_name_arabic_snapshot] [nvarchar](160) NOT NULL,
	[unit_of_measure_snapshot] [nvarchar](30) NOT NULL,
	[accepted_quantity] [decimal](19, 4) NOT NULL,
	[rejected_quantity] [decimal](19, 4) NOT NULL,
	[unit_cost_snapshot] [decimal](19, 4) NOT NULL,
	[tax_amount] [decimal](19, 4) NOT NULL,
	[total_amount] [decimal](19, 4) NOT NULL,
	[display_order] [int] NOT NULL,
	[rejection_reason] [nvarchar](1000) NULL,
	[notes] [nvarchar](1000) NULL,
	[created_at_utc] [datetime2](6) NOT NULL,
	[updated_at_utc] [datetime2](6) NULL,
	[version_number] [bigint] NOT NULL,
	[created_by_user_id] [bigint] NULL,
	[updated_by_user_id] [bigint] NULL,
 CONSTRAINT [PK_goods_receipt_lines] PRIMARY KEY CLUSTERED 
(
	[id] ASC
)WITH (PAD_INDEX = OFF, STATISTICS_NORECOMPUTE = OFF, IGNORE_DUP_KEY = OFF, ALLOW_ROW_LOCKS = ON, ALLOW_PAGE_LOCKS = ON, OPTIMIZE_FOR_SEQUENTIAL_KEY = OFF) ON [PRIMARY],
 CONSTRAINT [AK_goods_receipt_lines_id_salon_id] UNIQUE NONCLUSTERED 
(
	[id] ASC,
	[salon_id] ASC
)WITH (PAD_INDEX = OFF, STATISTICS_NORECOMPUTE = OFF, IGNORE_DUP_KEY = OFF, ALLOW_ROW_LOCKS = ON, ALLOW_PAGE_LOCKS = ON, OPTIMIZE_FOR_SEQUENTIAL_KEY = OFF) ON [PRIMARY]
) ON [PRIMARY]
GO
/****** Object:  Table [dbo].[goods_receipt_status_history]    Script Date: 21/11/2026 01:38:05 م ******/
SET ANSI_NULLS ON
GO
SET QUOTED_IDENTIFIER ON
GO
CREATE TABLE [dbo].[goods_receipt_status_history](
	[id] [bigint] IDENTITY(1,1) NOT NULL,
	[salon_id] [bigint] NOT NULL,
	[goods_receipt_id] [bigint] NOT NULL,
	[from_status] [nvarchar](30) NULL,
	[to_status] [nvarchar](30) NOT NULL,
	[reason] [nvarchar](1000) NULL,
	[changed_at_utc] [datetime2](6) NOT NULL,
	[changed_by_user_id] [bigint] NULL,
	[branch_id_snapshot] [bigint] NOT NULL,
	[metadata_json] [nvarchar](4000) NULL,
	[created_at_utc] [datetime2](6) NOT NULL,
	[updated_at_utc] [datetime2](6) NULL,
	[version_number] [bigint] NOT NULL,
 CONSTRAINT [PK_goods_receipt_status_history] PRIMARY KEY CLUSTERED 
(
	[id] ASC
)WITH (PAD_INDEX = OFF, STATISTICS_NORECOMPUTE = OFF, IGNORE_DUP_KEY = OFF, ALLOW_ROW_LOCKS = ON, ALLOW_PAGE_LOCKS = ON, OPTIMIZE_FOR_SEQUENTIAL_KEY = OFF) ON [PRIMARY]
) ON [PRIMARY]
GO
/****** Object:  Table [dbo].[goods_receipts]    Script Date: 21/11/2026 01:38:05 م ******/
SET ANSI_NULLS ON
GO
SET QUOTED_IDENTIFIER ON
GO
CREATE TABLE [dbo].[goods_receipts](
	[id] [bigint] IDENTITY(1,1) NOT NULL,
	[salon_id] [bigint] NOT NULL,
	[branch_id] [bigint] NOT NULL,
	[purchase_order_id] [bigint] NOT NULL,
	[supplier_id] [bigint] NOT NULL,
	[receipt_number] [nvarchar](60) NULL,
	[status] [nvarchar](30) NOT NULL,
	[supplier_invoice_number] [nvarchar](100) NULL,
	[supplier_invoice_date] [date] NULL,
	[local_receipt_date] [date] NOT NULL,
	[currency_code_snapshot] [nvarchar](3) NOT NULL,
	[currency_decimal_digits_snapshot] [int] NOT NULL,
	[time_zone_id_snapshot] [nvarchar](100) NOT NULL,
	[subtotal_amount] [decimal](19, 4) NOT NULL,
	[tax_amount] [decimal](19, 4) NOT NULL,
	[total_amount] [decimal](19, 4) NOT NULL,
	[notes] [nvarchar](2000) NULL,
	[idempotency_key] [nvarchar](160) NULL,
	[posted_at_utc] [datetime2](6) NULL,
	[voided_at_utc] [datetime2](6) NULL,
	[void_reason] [nvarchar](1000) NULL,
	[posted_stock_transaction_id] [bigint] NULL,
	[reversal_stock_transaction_id] [bigint] NULL,
	[created_at_utc] [datetime2](6) NOT NULL,
	[updated_at_utc] [datetime2](6) NULL,
	[version_number] [bigint] NOT NULL,
	[created_by_user_id] [bigint] NULL,
	[updated_by_user_id] [bigint] NULL,
 CONSTRAINT [PK_goods_receipts] PRIMARY KEY CLUSTERED 
(
	[id] ASC
)WITH (PAD_INDEX = OFF, STATISTICS_NORECOMPUTE = OFF, IGNORE_DUP_KEY = OFF, ALLOW_ROW_LOCKS = ON, ALLOW_PAGE_LOCKS = ON, OPTIMIZE_FOR_SEQUENTIAL_KEY = OFF) ON [PRIMARY],
 CONSTRAINT [AK_goods_receipts_id_salon_id] UNIQUE NONCLUSTERED 
(
	[id] ASC,
	[salon_id] ASC
)WITH (PAD_INDEX = OFF, STATISTICS_NORECOMPUTE = OFF, IGNORE_DUP_KEY = OFF, ALLOW_ROW_LOCKS = ON, ALLOW_PAGE_LOCKS = ON, OPTIMIZE_FOR_SEQUENTIAL_KEY = OFF) ON [PRIMARY],
 CONSTRAINT [AK_goods_receipts_id_salon_id_purchase_order_id] UNIQUE NONCLUSTERED 
(
	[id] ASC,
	[salon_id] ASC,
	[purchase_order_id] ASC
)WITH (PAD_INDEX = OFF, STATISTICS_NORECOMPUTE = OFF, IGNORE_DUP_KEY = OFF, ALLOW_ROW_LOCKS = ON, ALLOW_PAGE_LOCKS = ON, OPTIMIZE_FOR_SEQUENTIAL_KEY = OFF) ON [PRIMARY]
) ON [PRIMARY]
GO
/****** Object:  Table [dbo].[idempotency_records]    Script Date: 21/11/2026 01:38:05 م ******/
SET ANSI_NULLS ON
GO
SET QUOTED_IDENTIFIER ON
GO
CREATE TABLE [dbo].[idempotency_records](
	[id] [bigint] IDENTITY(1,1) NOT NULL,
	[scope] [nvarchar](120) NOT NULL,
	[idempotency_key] [nvarchar](160) NOT NULL,
	[request_hash] [nvarchar](128) NOT NULL,
	[response_status_code] [int] NULL,
	[response_body_json] [nvarchar](max) NULL,
	[expires_at_utc] [datetime2](6) NOT NULL,
	[created_at_utc] [datetime2](6) NOT NULL,
	[updated_at_utc] [datetime2](6) NULL,
	[version_number] [bigint] NOT NULL,
 CONSTRAINT [PK_idempotency_records] PRIMARY KEY CLUSTERED 
(
	[id] ASC
)WITH (PAD_INDEX = OFF, STATISTICS_NORECOMPUTE = OFF, IGNORE_DUP_KEY = OFF, ALLOW_ROW_LOCKS = ON, ALLOW_PAGE_LOCKS = ON, OPTIMIZE_FOR_SEQUENTIAL_KEY = OFF) ON [PRIMARY]
) ON [PRIMARY] TEXTIMAGE_ON [PRIMARY]
GO
/****** Object:  Table [dbo].[inventory_transfer_lines]    Script Date: 21/11/2026 01:38:05 م ******/
SET ANSI_NULLS ON
GO
SET QUOTED_IDENTIFIER ON
GO
CREATE TABLE [dbo].[inventory_transfer_lines](
	[id] [bigint] IDENTITY(1,1) NOT NULL,
	[salon_id] [bigint] NOT NULL,
	[inventory_transfer_id] [bigint] NOT NULL,
	[product_id] [bigint] NOT NULL,
	[product_code_snapshot] [nvarchar](50) NOT NULL,
	[product_name_english_snapshot] [nvarchar](160) NOT NULL,
	[product_name_arabic_snapshot] [nvarchar](160) NOT NULL,
	[unit_of_measure_snapshot] [nvarchar](30) NOT NULL,
	[requested_quantity] [decimal](19, 4) NOT NULL,
	[shipped_quantity] [decimal](19, 4) NOT NULL,
	[received_quantity] [decimal](19, 4) NOT NULL,
	[unit_cost_snapshot] [decimal](19, 4) NOT NULL,
	[display_order] [int] NOT NULL,
	[notes] [nvarchar](1000) NULL,
	[created_at_utc] [datetime2](6) NOT NULL,
	[updated_at_utc] [datetime2](6) NULL,
	[version_number] [bigint] NOT NULL,
	[created_by_user_id] [bigint] NULL,
	[updated_by_user_id] [bigint] NULL,
 CONSTRAINT [PK_inventory_transfer_lines] PRIMARY KEY CLUSTERED 
(
	[id] ASC
)WITH (PAD_INDEX = OFF, STATISTICS_NORECOMPUTE = OFF, IGNORE_DUP_KEY = OFF, ALLOW_ROW_LOCKS = ON, ALLOW_PAGE_LOCKS = ON, OPTIMIZE_FOR_SEQUENTIAL_KEY = OFF) ON [PRIMARY],
 CONSTRAINT [AK_inventory_transfer_lines_id_salon_id] UNIQUE NONCLUSTERED 
(
	[id] ASC,
	[salon_id] ASC
)WITH (PAD_INDEX = OFF, STATISTICS_NORECOMPUTE = OFF, IGNORE_DUP_KEY = OFF, ALLOW_ROW_LOCKS = ON, ALLOW_PAGE_LOCKS = ON, OPTIMIZE_FOR_SEQUENTIAL_KEY = OFF) ON [PRIMARY]
) ON [PRIMARY]
GO
/****** Object:  Table [dbo].[inventory_transfer_status_history]    Script Date: 21/11/2026 01:38:05 م ******/
SET ANSI_NULLS ON
GO
SET QUOTED_IDENTIFIER ON
GO
CREATE TABLE [dbo].[inventory_transfer_status_history](
	[id] [bigint] IDENTITY(1,1) NOT NULL,
	[salon_id] [bigint] NOT NULL,
	[inventory_transfer_id] [bigint] NOT NULL,
	[from_status] [nvarchar](30) NULL,
	[to_status] [nvarchar](30) NOT NULL,
	[reason] [nvarchar](1000) NULL,
	[changed_at_utc] [datetime2](6) NOT NULL,
	[changed_by_user_id] [bigint] NULL,
	[branch_id_snapshot] [bigint] NULL,
	[metadata_json] [nvarchar](4000) NULL,
	[created_at_utc] [datetime2](6) NOT NULL,
	[updated_at_utc] [datetime2](6) NULL,
	[version_number] [bigint] NOT NULL,
 CONSTRAINT [PK_inventory_transfer_status_history] PRIMARY KEY CLUSTERED 
(
	[id] ASC
)WITH (PAD_INDEX = OFF, STATISTICS_NORECOMPUTE = OFF, IGNORE_DUP_KEY = OFF, ALLOW_ROW_LOCKS = ON, ALLOW_PAGE_LOCKS = ON, OPTIMIZE_FOR_SEQUENTIAL_KEY = OFF) ON [PRIMARY]
) ON [PRIMARY]
GO
/****** Object:  Table [dbo].[inventory_transfers]    Script Date: 21/11/2026 01:38:05 م ******/
SET ANSI_NULLS ON
GO
SET QUOTED_IDENTIFIER ON
GO
CREATE TABLE [dbo].[inventory_transfers](
	[id] [bigint] IDENTITY(1,1) NOT NULL,
	[salon_id] [bigint] NOT NULL,
	[source_branch_id] [bigint] NOT NULL,
	[destination_branch_id] [bigint] NOT NULL,
	[transfer_number] [nvarchar](60) NULL,
	[status] [nvarchar](30) NOT NULL,
	[local_transfer_date] [date] NOT NULL,
	[time_zone_id_snapshot] [nvarchar](100) NOT NULL,
	[notes] [nvarchar](2000) NULL,
	[idempotency_key] [nvarchar](160) NULL,
	[cancellation_reason] [nvarchar](1000) NULL,
	[approved_at_utc] [datetime2](6) NULL,
	[shipped_at_utc] [datetime2](6) NULL,
	[received_at_utc] [datetime2](6) NULL,
	[cancelled_at_utc] [datetime2](6) NULL,
	[outbound_stock_transaction_id] [bigint] NULL,
	[inbound_stock_transaction_id] [bigint] NULL,
	[created_at_utc] [datetime2](6) NOT NULL,
	[updated_at_utc] [datetime2](6) NULL,
	[version_number] [bigint] NOT NULL,
	[created_by_user_id] [bigint] NULL,
	[updated_by_user_id] [bigint] NULL,
 CONSTRAINT [PK_inventory_transfers] PRIMARY KEY CLUSTERED 
(
	[id] ASC
)WITH (PAD_INDEX = OFF, STATISTICS_NORECOMPUTE = OFF, IGNORE_DUP_KEY = OFF, ALLOW_ROW_LOCKS = ON, ALLOW_PAGE_LOCKS = ON, OPTIMIZE_FOR_SEQUENTIAL_KEY = OFF) ON [PRIMARY],
 CONSTRAINT [AK_inventory_transfers_id_salon_id] UNIQUE NONCLUSTERED 
(
	[id] ASC,
	[salon_id] ASC
)WITH (PAD_INDEX = OFF, STATISTICS_NORECOMPUTE = OFF, IGNORE_DUP_KEY = OFF, ALLOW_ROW_LOCKS = ON, ALLOW_PAGE_LOCKS = ON, OPTIMIZE_FOR_SEQUENTIAL_KEY = OFF) ON [PRIMARY]
) ON [PRIMARY]
GO
/****** Object:  Table [dbo].[invoice_adjustment_allocations]    Script Date: 21/11/2026 01:38:05 م ******/
SET ANSI_NULLS ON
GO
SET QUOTED_IDENTIFIER ON
GO
CREATE TABLE [dbo].[invoice_adjustment_allocations](
	[id] [bigint] IDENTITY(1,1) NOT NULL,
	[salon_id] [bigint] NOT NULL,
	[invoice_id] [bigint] NOT NULL,
	[invoice_adjustment_id] [bigint] NOT NULL,
	[invoice_line_id] [bigint] NOT NULL,
	[allocated_amount] [decimal](19, 4) NOT NULL,
	[display_order] [int] NOT NULL,
	[created_at_utc] [datetime2](6) NOT NULL,
	[updated_at_utc] [datetime2](6) NULL,
	[version_number] [bigint] NOT NULL,
	[created_by_user_id] [bigint] NULL,
	[updated_by_user_id] [bigint] NULL,
 CONSTRAINT [PK_invoice_adjustment_allocations] PRIMARY KEY CLUSTERED 
(
	[id] ASC
)WITH (PAD_INDEX = OFF, STATISTICS_NORECOMPUTE = OFF, IGNORE_DUP_KEY = OFF, ALLOW_ROW_LOCKS = ON, ALLOW_PAGE_LOCKS = ON, OPTIMIZE_FOR_SEQUENTIAL_KEY = OFF) ON [PRIMARY]
) ON [PRIMARY]
GO
/****** Object:  Table [dbo].[invoice_adjustments]    Script Date: 21/11/2026 01:38:05 م ******/
SET ANSI_NULLS ON
GO
SET QUOTED_IDENTIFIER ON
GO
CREATE TABLE [dbo].[invoice_adjustments](
	[id] [bigint] IDENTITY(1,1) NOT NULL,
	[salon_id] [bigint] NOT NULL,
	[invoice_id] [bigint] NOT NULL,
	[invoice_line_id] [bigint] NULL,
	[scope] [nvarchar](20) NOT NULL,
	[adjustment_type] [nvarchar](40) NOT NULL,
	[calculation_method] [nvarchar](20) NOT NULL,
	[requested_value] [decimal](19, 4) NOT NULL,
	[calculated_amount] [decimal](19, 4) NOT NULL,
	[reason] [nvarchar](1000) NULL,
	[source_membership_subscription_id] [bigint] NULL,
	[source_loyalty_transaction_id] [bigint] NULL,
	[source_customer_package_id] [bigint] NULL,
	[loyalty_points_snapshot] [bigint] NULL,
	[loyalty_conversion_rate_snapshot] [decimal](19, 4) NULL,
	[package_covered_quantity_snapshot] [decimal](19, 4) NULL,
	[display_order] [int] NOT NULL,
	[created_at_utc] [datetime2](6) NOT NULL,
	[updated_at_utc] [datetime2](6) NULL,
	[version_number] [bigint] NOT NULL,
	[created_by_user_id] [bigint] NULL,
	[updated_by_user_id] [bigint] NULL,
 CONSTRAINT [PK_invoice_adjustments] PRIMARY KEY CLUSTERED 
(
	[id] ASC
)WITH (PAD_INDEX = OFF, STATISTICS_NORECOMPUTE = OFF, IGNORE_DUP_KEY = OFF, ALLOW_ROW_LOCKS = ON, ALLOW_PAGE_LOCKS = ON, OPTIMIZE_FOR_SEQUENTIAL_KEY = OFF) ON [PRIMARY],
 CONSTRAINT [AK_invoice_adjustments_id_salon_id_invoice_id] UNIQUE NONCLUSTERED 
(
	[id] ASC,
	[salon_id] ASC,
	[invoice_id] ASC
)WITH (PAD_INDEX = OFF, STATISTICS_NORECOMPUTE = OFF, IGNORE_DUP_KEY = OFF, ALLOW_ROW_LOCKS = ON, ALLOW_PAGE_LOCKS = ON, OPTIMIZE_FOR_SEQUENTIAL_KEY = OFF) ON [PRIMARY]
) ON [PRIMARY]
GO
/****** Object:  Table [dbo].[invoice_line_employees]    Script Date: 21/11/2026 01:38:05 م ******/
SET ANSI_NULLS ON
GO
SET QUOTED_IDENTIFIER ON
GO
CREATE TABLE [dbo].[invoice_line_employees](
	[id] [bigint] IDENTITY(1,1) NOT NULL,
	[salon_id] [bigint] NOT NULL,
	[invoice_id] [bigint] NOT NULL,
	[invoice_line_id] [bigint] NOT NULL,
	[employee_id] [bigint] NOT NULL,
	[employee_code_snapshot] [nvarchar](50) NOT NULL,
	[employee_name_english_snapshot] [nvarchar](160) NOT NULL,
	[employee_name_arabic_snapshot] [nvarchar](160) NOT NULL,
	[is_primary] [bit] NOT NULL,
	[contribution_method] [nvarchar](30) NOT NULL,
	[contribution_value] [decimal](9, 4) NULL,
	[created_at_utc] [datetime2](6) NOT NULL,
	[updated_at_utc] [datetime2](6) NULL,
	[version_number] [bigint] NOT NULL,
	[created_by_user_id] [bigint] NULL,
	[updated_by_user_id] [bigint] NULL,
 CONSTRAINT [PK_invoice_line_employees] PRIMARY KEY CLUSTERED 
(
	[id] ASC
)WITH (PAD_INDEX = OFF, STATISTICS_NORECOMPUTE = OFF, IGNORE_DUP_KEY = OFF, ALLOW_ROW_LOCKS = ON, ALLOW_PAGE_LOCKS = ON, OPTIMIZE_FOR_SEQUENTIAL_KEY = OFF) ON [PRIMARY],
 CONSTRAINT [AK_invoice_line_employees_id_salon_id_invoice_id_invoice_line_id_employee_id] UNIQUE NONCLUSTERED 
(
	[id] ASC,
	[salon_id] ASC,
	[invoice_id] ASC,
	[invoice_line_id] ASC,
	[employee_id] ASC
)WITH (PAD_INDEX = OFF, STATISTICS_NORECOMPUTE = OFF, IGNORE_DUP_KEY = OFF, ALLOW_ROW_LOCKS = ON, ALLOW_PAGE_LOCKS = ON, OPTIMIZE_FOR_SEQUENTIAL_KEY = OFF) ON [PRIMARY]
) ON [PRIMARY]
GO
/****** Object:  Table [dbo].[invoice_line_tax_components]    Script Date: 21/11/2026 01:38:05 م ******/
SET ANSI_NULLS ON
GO
SET QUOTED_IDENTIFIER ON
GO
CREATE TABLE [dbo].[invoice_line_tax_components](
	[id] [bigint] IDENTITY(1,1) NOT NULL,
	[salon_id] [bigint] NOT NULL,
	[invoice_id] [bigint] NOT NULL,
	[invoice_line_id] [bigint] NOT NULL,
	[source_tax_scheme_id] [bigint] NULL,
	[source_tax_component_id] [bigint] NULL,
	[component_code_snapshot] [nvarchar](50) NOT NULL,
	[component_name_english_snapshot] [nvarchar](160) NOT NULL,
	[component_name_arabic_snapshot] [nvarchar](160) NOT NULL,
	[prices_include_tax_snapshot] [bit] NOT NULL,
	[tax_rate_percentage] [decimal](7, 4) NOT NULL,
	[taxable_amount] [decimal](19, 4) NOT NULL,
	[tax_amount] [decimal](19, 4) NOT NULL,
	[calculation_order] [int] NOT NULL,
	[display_order] [int] NOT NULL,
	[created_at_utc] [datetime2](6) NOT NULL,
	[updated_at_utc] [datetime2](6) NULL,
	[version_number] [bigint] NOT NULL,
	[created_by_user_id] [bigint] NULL,
	[updated_by_user_id] [bigint] NULL,
 CONSTRAINT [PK_invoice_line_tax_components] PRIMARY KEY CLUSTERED 
(
	[id] ASC
)WITH (PAD_INDEX = OFF, STATISTICS_NORECOMPUTE = OFF, IGNORE_DUP_KEY = OFF, ALLOW_ROW_LOCKS = ON, ALLOW_PAGE_LOCKS = ON, OPTIMIZE_FOR_SEQUENTIAL_KEY = OFF) ON [PRIMARY]
) ON [PRIMARY]
GO
/****** Object:  Table [dbo].[invoice_lines]    Script Date: 21/11/2026 01:38:05 م ******/
SET ANSI_NULLS ON
GO
SET QUOTED_IDENTIFIER ON
GO
CREATE TABLE [dbo].[invoice_lines](
	[id] [bigint] IDENTITY(1,1) NOT NULL,
	[salon_id] [bigint] NOT NULL,
	[invoice_id] [bigint] NOT NULL,
	[line_type] [nvarchar](30) NOT NULL,
	[service_id] [bigint] NULL,
	[product_id] [bigint] NULL,
	[membership_plan_id] [bigint] NULL,
	[service_package_id] [bigint] NULL,
	[appointment_service_id] [bigint] NULL,
	[item_code_snapshot] [nvarchar](50) NOT NULL,
	[item_name_english_snapshot] [nvarchar](200) NOT NULL,
	[item_name_arabic_snapshot] [nvarchar](200) NOT NULL,
	[unit_of_measure_snapshot] [nvarchar](30) NULL,
	[quantity] [decimal](19, 4) NOT NULL,
	[catalog_unit_price_snapshot] [decimal](19, 4) NOT NULL,
	[charged_unit_price_snapshot] [decimal](19, 4) NOT NULL,
	[price_override_reason] [nvarchar](1000) NULL,
	[product_unit_cost_snapshot] [decimal](19, 4) NULL,
	[product_total_cost_snapshot] [decimal](19, 4) NULL,
	[gross_amount] [decimal](19, 4) NOT NULL,
	[line_adjustment_amount] [decimal](19, 4) NOT NULL,
	[allocated_invoice_adjustment_amount] [decimal](19, 4) NOT NULL,
	[discounted_amount] [decimal](19, 4) NOT NULL,
	[taxable_base_amount] [decimal](19, 4) NOT NULL,
	[tax_amount] [decimal](19, 4) NOT NULL,
	[line_total_amount] [decimal](19, 4) NOT NULL,
	[prices_include_tax_snapshot] [bit] NOT NULL,
	[display_order] [int] NOT NULL,
	[item_reference_id] [bigint] NOT NULL,
	[created_at_utc] [datetime2](6) NOT NULL,
	[updated_at_utc] [datetime2](6) NULL,
	[version_number] [bigint] NOT NULL,
	[created_by_user_id] [bigint] NULL,
	[updated_by_user_id] [bigint] NULL,
 CONSTRAINT [PK_invoice_lines] PRIMARY KEY CLUSTERED 
(
	[id] ASC
)WITH (PAD_INDEX = OFF, STATISTICS_NORECOMPUTE = OFF, IGNORE_DUP_KEY = OFF, ALLOW_ROW_LOCKS = ON, ALLOW_PAGE_LOCKS = ON, OPTIMIZE_FOR_SEQUENTIAL_KEY = OFF) ON [PRIMARY],
 CONSTRAINT [AK_invoice_lines_id_salon_id] UNIQUE NONCLUSTERED 
(
	[id] ASC,
	[salon_id] ASC
)WITH (PAD_INDEX = OFF, STATISTICS_NORECOMPUTE = OFF, IGNORE_DUP_KEY = OFF, ALLOW_ROW_LOCKS = ON, ALLOW_PAGE_LOCKS = ON, OPTIMIZE_FOR_SEQUENTIAL_KEY = OFF) ON [PRIMARY],
 CONSTRAINT [AK_invoice_lines_id_salon_id_invoice_id] UNIQUE NONCLUSTERED 
(
	[id] ASC,
	[salon_id] ASC,
	[invoice_id] ASC
)WITH (PAD_INDEX = OFF, STATISTICS_NORECOMPUTE = OFF, IGNORE_DUP_KEY = OFF, ALLOW_ROW_LOCKS = ON, ALLOW_PAGE_LOCKS = ON, OPTIMIZE_FOR_SEQUENTIAL_KEY = OFF) ON [PRIMARY],
 CONSTRAINT [AK_invoice_lines_id_salon_id_invoice_id_line_type_item_reference_id] UNIQUE NONCLUSTERED 
(
	[id] ASC,
	[salon_id] ASC,
	[invoice_id] ASC,
	[line_type] ASC,
	[item_reference_id] ASC
)WITH (PAD_INDEX = OFF, STATISTICS_NORECOMPUTE = OFF, IGNORE_DUP_KEY = OFF, ALLOW_ROW_LOCKS = ON, ALLOW_PAGE_LOCKS = ON, OPTIMIZE_FOR_SEQUENTIAL_KEY = OFF) ON [PRIMARY]
) ON [PRIMARY]
GO
/****** Object:  Table [dbo].[invoice_lines_temp]    Script Date: 21/11/2026 01:38:05 م ******/
SET ANSI_NULLS ON
GO
SET QUOTED_IDENTIFIER ON
GO
CREATE TABLE [dbo].[invoice_lines_temp](
	[id] [bigint] IDENTITY(1,1) NOT NULL,
	[salon_id] [bigint] NOT NULL,
	[branch_id] [bigint] NOT NULL,
	[pos_no] [int] NOT NULL,
	[user_id] [bigint] NOT NULL,
	[line_key] [nvarchar](160) NOT NULL,
	[display_order] [int] NOT NULL,
	[line_json] [nvarchar](max) NOT NULL,
	[draft_context_json] [nvarchar](max) NOT NULL,
	[created_at_utc] [datetime2](6) NOT NULL,
	[updated_at_utc] [datetime2](6) NULL,
	[created_by_user_id] [bigint] NULL,
	[updated_by_user_id] [bigint] NULL,
	[version_number] [bigint] NOT NULL,
 CONSTRAINT [PK_invoice_lines_temp] PRIMARY KEY CLUSTERED 
(
	[id] ASC
)WITH (PAD_INDEX = OFF, STATISTICS_NORECOMPUTE = OFF, IGNORE_DUP_KEY = OFF, ALLOW_ROW_LOCKS = ON, ALLOW_PAGE_LOCKS = ON, OPTIMIZE_FOR_SEQUENTIAL_KEY = OFF) ON [PRIMARY]
) ON [PRIMARY] TEXTIMAGE_ON [PRIMARY]
GO
/****** Object:  Table [dbo].[invoice_payment_status_history]    Script Date: 21/11/2026 01:38:05 م ******/
SET ANSI_NULLS ON
GO
SET QUOTED_IDENTIFIER ON
GO
CREATE TABLE [dbo].[invoice_payment_status_history](
	[id] [bigint] IDENTITY(1,1) NOT NULL,
	[salon_id] [bigint] NOT NULL,
	[branch_id] [bigint] NOT NULL,
	[invoice_id] [bigint] NOT NULL,
	[invoice_payment_id] [bigint] NOT NULL,
	[from_status] [nvarchar](20) NULL,
	[to_status] [nvarchar](20) NOT NULL,
	[reason] [nvarchar](1000) NULL,
	[changed_at_utc] [datetime2](6) NOT NULL,
	[changed_by_user_id] [bigint] NULL,
	[metadata_json] [nvarchar](4000) NULL,
	[created_at_utc] [datetime2](6) NOT NULL,
	[updated_at_utc] [datetime2](6) NULL,
	[version_number] [bigint] NOT NULL,
 CONSTRAINT [PK_invoice_payment_status_history] PRIMARY KEY CLUSTERED 
(
	[id] ASC
)WITH (PAD_INDEX = OFF, STATISTICS_NORECOMPUTE = OFF, IGNORE_DUP_KEY = OFF, ALLOW_ROW_LOCKS = ON, ALLOW_PAGE_LOCKS = ON, OPTIMIZE_FOR_SEQUENTIAL_KEY = OFF) ON [PRIMARY]
) ON [PRIMARY]
GO
/****** Object:  Table [dbo].[invoice_payments]    Script Date: 21/11/2026 01:38:05 م ******/
SET ANSI_NULLS ON
GO
SET QUOTED_IDENTIFIER ON
GO
CREATE TABLE [dbo].[invoice_payments](
	[id] [bigint] IDENTITY(1,1) NOT NULL,
	[salon_id] [bigint] NOT NULL,
	[branch_id] [bigint] NOT NULL,
	[invoice_id] [bigint] NOT NULL,
	[sales_return_id] [bigint] NULL,
	[parent_payment_id] [bigint] NULL,
	[payment_number] [nvarchar](60) NOT NULL,
	[salon_payment_method_id] [bigint] NOT NULL,
	[payment_method_id] [bigint] NOT NULL,
	[method_code_snapshot] [nvarchar](30) NOT NULL,
	[method_name_snapshot] [nvarchar](120) NOT NULL,
	[provider_code_snapshot] [nvarchar](80) NULL,
	[direction] [nvarchar](20) NOT NULL,
	[status] [nvarchar](20) NOT NULL,
	[amount] [decimal](19, 4) NOT NULL,
	[cash_tendered_amount] [decimal](19, 4) NULL,
	[cash_change_returned_amount] [decimal](19, 4) NULL,
	[currency_code_snapshot] [nvarchar](3) NOT NULL,
	[currency_decimal_digits_snapshot] [int] NOT NULL,
	[external_reference] [nvarchar](160) NULL,
	[provider_transaction_id] [nvarchar](160) NULL,
	[masked_display_value] [nvarchar](160) NULL,
	[idempotency_key] [nvarchar](160) NOT NULL,
	[request_hash] [nvarchar](64) NOT NULL,
	[initiated_at_utc] [datetime2](6) NOT NULL,
	[succeeded_at_utc] [datetime2](6) NULL,
	[failed_at_utc] [datetime2](6) NULL,
	[cancelled_at_utc] [datetime2](6) NULL,
	[reason] [nvarchar](1000) NULL,
	[failure_reason] [nvarchar](1000) NULL,
	[metadata_json] [nvarchar](max) NULL,
	[created_at_utc] [datetime2](6) NOT NULL,
	[updated_at_utc] [datetime2](6) NULL,
	[version_number] [bigint] NOT NULL,
	[created_by_user_id] [bigint] NULL,
	[updated_by_user_id] [bigint] NULL,
 CONSTRAINT [PK_invoice_payments] PRIMARY KEY CLUSTERED 
(
	[id] ASC
)WITH (PAD_INDEX = OFF, STATISTICS_NORECOMPUTE = OFF, IGNORE_DUP_KEY = OFF, ALLOW_ROW_LOCKS = ON, ALLOW_PAGE_LOCKS = ON, OPTIMIZE_FOR_SEQUENTIAL_KEY = OFF) ON [PRIMARY],
 CONSTRAINT [AK_invoice_payments_id_salon_id_branch_id_invoice_id] UNIQUE NONCLUSTERED 
(
	[id] ASC,
	[salon_id] ASC,
	[branch_id] ASC,
	[invoice_id] ASC
)WITH (PAD_INDEX = OFF, STATISTICS_NORECOMPUTE = OFF, IGNORE_DUP_KEY = OFF, ALLOW_ROW_LOCKS = ON, ALLOW_PAGE_LOCKS = ON, OPTIMIZE_FOR_SEQUENTIAL_KEY = OFF) ON [PRIMARY]
) ON [PRIMARY] TEXTIMAGE_ON [PRIMARY]
GO
/****** Object:  Table [dbo].[invoice_status_history]    Script Date: 21/11/2026 01:38:05 م ******/
SET ANSI_NULLS ON
GO
SET QUOTED_IDENTIFIER ON
GO
CREATE TABLE [dbo].[invoice_status_history](
	[id] [bigint] IDENTITY(1,1) NOT NULL,
	[salon_id] [bigint] NOT NULL,
	[branch_id] [bigint] NOT NULL,
	[invoice_id] [bigint] NOT NULL,
	[event_type] [nvarchar](20) NOT NULL,
	[from_commercial_status] [nvarchar](30) NULL,
	[to_commercial_status] [nvarchar](30) NULL,
	[from_settlement_status] [nvarchar](30) NULL,
	[to_settlement_status] [nvarchar](30) NULL,
	[reason] [nvarchar](1000) NULL,
	[changed_at_utc] [datetime2](6) NOT NULL,
	[changed_by_user_id] [bigint] NULL,
	[metadata_json] [nvarchar](4000) NULL,
	[created_at_utc] [datetime2](6) NOT NULL,
	[updated_at_utc] [datetime2](6) NULL,
	[version_number] [bigint] NOT NULL,
 CONSTRAINT [PK_invoice_status_history] PRIMARY KEY CLUSTERED 
(
	[id] ASC
)WITH (PAD_INDEX = OFF, STATISTICS_NORECOMPUTE = OFF, IGNORE_DUP_KEY = OFF, ALLOW_ROW_LOCKS = ON, ALLOW_PAGE_LOCKS = ON, OPTIMIZE_FOR_SEQUENTIAL_KEY = OFF) ON [PRIMARY]
) ON [PRIMARY]
GO
/****** Object:  Table [dbo].[languages]    Script Date: 21/11/2026 01:38:05 م ******/
SET ANSI_NULLS ON
GO
SET QUOTED_IDENTIFIER ON
GO
CREATE TABLE [dbo].[languages](
	[id] [bigint] IDENTITY(1,1) NOT NULL,
	[code] [nvarchar](10) NOT NULL,
	[name] [nvarchar](80) NOT NULL,
	[native_name] [nvarchar](80) NOT NULL,
	[is_right_to_left] [bit] NOT NULL,
	[created_at_utc] [datetime2](6) NOT NULL,
	[updated_at_utc] [datetime2](6) NULL,
	[version_number] [bigint] NOT NULL,
	[created_by_user_id] [bigint] NULL,
	[updated_by_user_id] [bigint] NULL,
	[is_active] [bit] NOT NULL,
	[deleted_at_utc] [datetime2](6) NULL,
 CONSTRAINT [PK_languages] PRIMARY KEY CLUSTERED 
(
	[id] ASC
)WITH (PAD_INDEX = OFF, STATISTICS_NORECOMPUTE = OFF, IGNORE_DUP_KEY = OFF, ALLOW_ROW_LOCKS = ON, ALLOW_PAGE_LOCKS = ON, OPTIMIZE_FOR_SEQUENTIAL_KEY = OFF) ON [PRIMARY]
) ON [PRIMARY]
GO
/****** Object:  Table [dbo].[loyalty_accounts]    Script Date: 21/11/2026 01:38:05 م ******/
SET ANSI_NULLS ON
GO
SET QUOTED_IDENTIFIER ON
GO
CREATE TABLE [dbo].[loyalty_accounts](
	[id] [bigint] IDENTITY(1,1) NOT NULL,
	[salon_id] [bigint] NOT NULL,
	[customer_id] [bigint] NOT NULL,
	[current_points] [bigint] NOT NULL,
	[last_transaction_at_utc] [datetime2](6) NULL,
	[created_at_utc] [datetime2](6) NOT NULL,
	[updated_at_utc] [datetime2](6) NULL,
	[version_number] [bigint] NOT NULL,
	[created_by_user_id] [bigint] NULL,
	[updated_by_user_id] [bigint] NULL,
 CONSTRAINT [PK_loyalty_accounts] PRIMARY KEY CLUSTERED 
(
	[id] ASC
)WITH (PAD_INDEX = OFF, STATISTICS_NORECOMPUTE = OFF, IGNORE_DUP_KEY = OFF, ALLOW_ROW_LOCKS = ON, ALLOW_PAGE_LOCKS = ON, OPTIMIZE_FOR_SEQUENTIAL_KEY = OFF) ON [PRIMARY],
 CONSTRAINT [AK_loyalty_accounts_id_salon_id] UNIQUE NONCLUSTERED 
(
	[id] ASC,
	[salon_id] ASC
)WITH (PAD_INDEX = OFF, STATISTICS_NORECOMPUTE = OFF, IGNORE_DUP_KEY = OFF, ALLOW_ROW_LOCKS = ON, ALLOW_PAGE_LOCKS = ON, OPTIMIZE_FOR_SEQUENTIAL_KEY = OFF) ON [PRIMARY],
 CONSTRAINT [AK_loyalty_accounts_id_salon_id_customer_id] UNIQUE NONCLUSTERED 
(
	[id] ASC,
	[salon_id] ASC,
	[customer_id] ASC
)WITH (PAD_INDEX = OFF, STATISTICS_NORECOMPUTE = OFF, IGNORE_DUP_KEY = OFF, ALLOW_ROW_LOCKS = ON, ALLOW_PAGE_LOCKS = ON, OPTIMIZE_FOR_SEQUENTIAL_KEY = OFF) ON [PRIMARY]
) ON [PRIMARY]
GO
/****** Object:  Table [dbo].[loyalty_transactions]    Script Date: 21/11/2026 01:38:05 م ******/
SET ANSI_NULLS ON
GO
SET QUOTED_IDENTIFIER ON
GO
CREATE TABLE [dbo].[loyalty_transactions](
	[id] [bigint] IDENTITY(1,1) NOT NULL,
	[salon_id] [bigint] NOT NULL,
	[loyalty_account_id] [bigint] NOT NULL,
	[customer_id] [bigint] NOT NULL,
	[branch_id] [bigint] NOT NULL,
	[reverses_transaction_id] [bigint] NULL,
	[invoice_id] [bigint] NULL,
	[invoice_line_id] [bigint] NULL,
	[sales_return_id] [bigint] NULL,
	[transaction_type] [nvarchar](30) NOT NULL,
	[points_delta] [bigint] NOT NULL,
	[balance_before] [bigint] NOT NULL,
	[balance_after] [bigint] NOT NULL,
	[source_type] [nvarchar](30) NOT NULL,
	[reference_type] [nvarchar](80) NULL,
	[reference_id] [nvarchar](160) NULL,
	[reason] [nvarchar](500) NOT NULL,
	[idempotency_key] [nvarchar](100) NOT NULL,
	[request_hash] [nvarchar](64) NOT NULL,
	[occurred_at_utc] [datetime2](6) NOT NULL,
	[created_at_utc] [datetime2](6) NOT NULL,
	[updated_at_utc] [datetime2](6) NULL,
	[version_number] [bigint] NOT NULL,
	[created_by_user_id] [bigint] NULL,
	[updated_by_user_id] [bigint] NULL,
 CONSTRAINT [PK_loyalty_transactions] PRIMARY KEY CLUSTERED 
(
	[id] ASC
)WITH (PAD_INDEX = OFF, STATISTICS_NORECOMPUTE = OFF, IGNORE_DUP_KEY = OFF, ALLOW_ROW_LOCKS = ON, ALLOW_PAGE_LOCKS = ON, OPTIMIZE_FOR_SEQUENTIAL_KEY = OFF) ON [PRIMARY],
 CONSTRAINT [AK_loyalty_transactions_id_salon_id] UNIQUE NONCLUSTERED 
(
	[id] ASC,
	[salon_id] ASC
)WITH (PAD_INDEX = OFF, STATISTICS_NORECOMPUTE = OFF, IGNORE_DUP_KEY = OFF, ALLOW_ROW_LOCKS = ON, ALLOW_PAGE_LOCKS = ON, OPTIMIZE_FOR_SEQUENTIAL_KEY = OFF) ON [PRIMARY],
 CONSTRAINT [AK_loyalty_transactions_id_salon_id_loyalty_account_id_customer_id] UNIQUE NONCLUSTERED 
(
	[id] ASC,
	[salon_id] ASC,
	[loyalty_account_id] ASC,
	[customer_id] ASC
)WITH (PAD_INDEX = OFF, STATISTICS_NORECOMPUTE = OFF, IGNORE_DUP_KEY = OFF, ALLOW_ROW_LOCKS = ON, ALLOW_PAGE_LOCKS = ON, OPTIMIZE_FOR_SEQUENTIAL_KEY = OFF) ON [PRIMARY]
) ON [PRIMARY]
GO
/****** Object:  Table [dbo].[membership_plans]    Script Date: 21/11/2026 01:38:05 م ******/
SET ANSI_NULLS ON
GO
SET QUOTED_IDENTIFIER ON
GO
CREATE TABLE [dbo].[membership_plans](
	[id] [bigint] IDENTITY(1,1) NOT NULL,
	[salon_id] [bigint] NOT NULL,
	[code] [nvarchar](50) NOT NULL,
	[name_english] [nvarchar](160) NOT NULL,
	[name_arabic] [nvarchar](160) NOT NULL,
	[artwork_url] [nvarchar](500) NULL,
	[description_english] [nvarchar](1000) NULL,
	[description_arabic] [nvarchar](1000) NULL,
	[price] [decimal](19, 4) NOT NULL,
	[validity_days] [int] NOT NULL,
	[discount_percentage] [decimal](7, 4) NOT NULL,
	[display_order] [int] NOT NULL,
	[created_at_utc] [datetime2](6) NOT NULL,
	[updated_at_utc] [datetime2](6) NULL,
	[version_number] [bigint] NOT NULL,
	[created_by_user_id] [bigint] NULL,
	[updated_by_user_id] [bigint] NULL,
	[is_active] [bit] NOT NULL,
	[deleted_at_utc] [datetime2](6) NULL,
 CONSTRAINT [PK_membership_plans] PRIMARY KEY CLUSTERED 
(
	[id] ASC
)WITH (PAD_INDEX = OFF, STATISTICS_NORECOMPUTE = OFF, IGNORE_DUP_KEY = OFF, ALLOW_ROW_LOCKS = ON, ALLOW_PAGE_LOCKS = ON, OPTIMIZE_FOR_SEQUENTIAL_KEY = OFF) ON [PRIMARY],
 CONSTRAINT [AK_membership_plans_id_salon_id] UNIQUE NONCLUSTERED 
(
	[id] ASC,
	[salon_id] ASC
)WITH (PAD_INDEX = OFF, STATISTICS_NORECOMPUTE = OFF, IGNORE_DUP_KEY = OFF, ALLOW_ROW_LOCKS = ON, ALLOW_PAGE_LOCKS = ON, OPTIMIZE_FOR_SEQUENTIAL_KEY = OFF) ON [PRIMARY]
) ON [PRIMARY]
GO
/****** Object:  Table [dbo].[membership_subscriptions]    Script Date: 21/11/2026 01:38:05 م ******/
SET ANSI_NULLS ON
GO
SET QUOTED_IDENTIFIER ON
GO
CREATE TABLE [dbo].[membership_subscriptions](
	[id] [bigint] IDENTITY(1,1) NOT NULL,
	[salon_id] [bigint] NOT NULL,
	[customer_id] [bigint] NOT NULL,
	[membership_plan_id] [bigint] NOT NULL,
	[purchase_branch_id] [bigint] NOT NULL,
	[renewed_from_subscription_id] [bigint] NULL,
	[purchase_invoice_id] [bigint] NULL,
	[purchase_invoice_line_id] [bigint] NULL,
	[purchase_invoice_line_type] [nvarchar](30) NULL,
	[plan_code_snapshot] [nvarchar](50) NOT NULL,
	[plan_name_english_snapshot] [nvarchar](160) NOT NULL,
	[plan_name_arabic_snapshot] [nvarchar](160) NOT NULL,
	[plan_price_snapshot] [decimal](19, 4) NOT NULL,
	[purchased_price] [decimal](19, 4) NOT NULL,
	[paid_amount] [decimal](19, 4) NOT NULL,
	[validity_days_snapshot] [int] NOT NULL,
	[discount_percentage_snapshot] [decimal](7, 4) NOT NULL,
	[purchase_date] [date] NOT NULL,
	[start_date] [date] NOT NULL,
	[expiry_date] [date] NOT NULL,
	[cancelled_at_utc] [datetime2](6) NULL,
	[cancellation_reason] [nvarchar](500) NULL,
	[created_at_utc] [datetime2](6) NOT NULL,
	[updated_at_utc] [datetime2](6) NULL,
	[version_number] [bigint] NOT NULL,
	[created_by_user_id] [bigint] NULL,
	[updated_by_user_id] [bigint] NULL,
 CONSTRAINT [PK_membership_subscriptions] PRIMARY KEY CLUSTERED 
(
	[id] ASC
)WITH (PAD_INDEX = OFF, STATISTICS_NORECOMPUTE = OFF, IGNORE_DUP_KEY = OFF, ALLOW_ROW_LOCKS = ON, ALLOW_PAGE_LOCKS = ON, OPTIMIZE_FOR_SEQUENTIAL_KEY = OFF) ON [PRIMARY],
 CONSTRAINT [AK_membership_subscriptions_id_salon_id] UNIQUE NONCLUSTERED 
(
	[id] ASC,
	[salon_id] ASC
)WITH (PAD_INDEX = OFF, STATISTICS_NORECOMPUTE = OFF, IGNORE_DUP_KEY = OFF, ALLOW_ROW_LOCKS = ON, ALLOW_PAGE_LOCKS = ON, OPTIMIZE_FOR_SEQUENTIAL_KEY = OFF) ON [PRIMARY],
 CONSTRAINT [AK_membership_subscriptions_id_salon_id_customer_id_membership_plan_id] UNIQUE NONCLUSTERED 
(
	[id] ASC,
	[salon_id] ASC,
	[customer_id] ASC,
	[membership_plan_id] ASC
)WITH (PAD_INDEX = OFF, STATISTICS_NORECOMPUTE = OFF, IGNORE_DUP_KEY = OFF, ALLOW_ROW_LOCKS = ON, ALLOW_PAGE_LOCKS = ON, OPTIMIZE_FOR_SEQUENTIAL_KEY = OFF) ON [PRIMARY]
) ON [PRIMARY]
GO
/****** Object:  Table [dbo].[module_catalog]    Script Date: 21/11/2026 01:38:05 م ******/
SET ANSI_NULLS ON
GO
SET QUOTED_IDENTIFIER ON
GO
CREATE TABLE [dbo].[module_catalog](
	[id] [bigint] IDENTITY(1,1) NOT NULL,
	[parent_module_id] [bigint] NULL,
	[code] [nvarchar](80) NOT NULL,
	[name] [nvarchar](120) NOT NULL,
	[description] [nvarchar](500) NULL,
	[is_core] [bit] NOT NULL,
	[created_at_utc] [datetime2](6) NOT NULL,
	[updated_at_utc] [datetime2](6) NULL,
	[version_number] [bigint] NOT NULL,
	[created_by_user_id] [bigint] NULL,
	[updated_by_user_id] [bigint] NULL,
	[is_active] [bit] NOT NULL,
	[deleted_at_utc] [datetime2](6) NULL,
 CONSTRAINT [PK_module_catalog] PRIMARY KEY CLUSTERED 
(
	[id] ASC
)WITH (PAD_INDEX = OFF, STATISTICS_NORECOMPUTE = OFF, IGNORE_DUP_KEY = OFF, ALLOW_ROW_LOCKS = ON, ALLOW_PAGE_LOCKS = ON, OPTIMIZE_FOR_SEQUENTIAL_KEY = OFF) ON [PRIMARY]
) ON [PRIMARY]
GO
/****** Object:  Table [dbo].[module_dependencies]    Script Date: 21/11/2026 01:38:05 م ******/
SET ANSI_NULLS ON
GO
SET QUOTED_IDENTIFIER ON
GO
CREATE TABLE [dbo].[module_dependencies](
	[module_id] [bigint] NOT NULL,
	[depends_on_module_id] [bigint] NOT NULL,
 CONSTRAINT [PK_module_dependencies] PRIMARY KEY CLUSTERED 
(
	[module_id] ASC,
	[depends_on_module_id] ASC
)WITH (PAD_INDEX = OFF, STATISTICS_NORECOMPUTE = OFF, IGNORE_DUP_KEY = OFF, ALLOW_ROW_LOCKS = ON, ALLOW_PAGE_LOCKS = ON, OPTIMIZE_FOR_SEQUENTIAL_KEY = OFF) ON [PRIMARY]
) ON [PRIMARY]
GO
/****** Object:  Table [dbo].[notification_templates]    Script Date: 21/11/2026 01:38:05 م ******/
SET ANSI_NULLS ON
GO
SET QUOTED_IDENTIFIER ON
GO
CREATE TABLE [dbo].[notification_templates](
	[id] [bigint] IDENTITY(1,1) NOT NULL,
	[salon_id] [bigint] NOT NULL,
	[branch_id] [bigint] NULL,
	[scope_type] [nvarchar](20) NOT NULL,
	[scope_id] [bigint] NOT NULL,
	[language_id] [bigint] NOT NULL,
	[code] [nvarchar](100) NOT NULL,
	[channel] [nvarchar](30) NOT NULL,
	[subject] [nvarchar](250) NULL,
	[banner_image_url] [nvarchar](500) NULL,
	[body] [nvarchar](max) NOT NULL,
	[created_at_utc] [datetime2](6) NOT NULL,
	[updated_at_utc] [datetime2](6) NULL,
	[version_number] [bigint] NOT NULL,
	[created_by_user_id] [bigint] NULL,
	[updated_by_user_id] [bigint] NULL,
	[is_active] [bit] NOT NULL,
	[deleted_at_utc] [datetime2](6) NULL,
 CONSTRAINT [PK_notification_templates] PRIMARY KEY CLUSTERED 
(
	[id] ASC
)WITH (PAD_INDEX = OFF, STATISTICS_NORECOMPUTE = OFF, IGNORE_DUP_KEY = OFF, ALLOW_ROW_LOCKS = ON, ALLOW_PAGE_LOCKS = ON, OPTIMIZE_FOR_SEQUENTIAL_KEY = OFF) ON [PRIMARY]
) ON [PRIMARY] TEXTIMAGE_ON [PRIMARY]
GO
/****** Object:  Table [dbo].[outbox_messages]    Script Date: 21/11/2026 01:38:05 م ******/
SET ANSI_NULLS ON
GO
SET QUOTED_IDENTIFIER ON
GO
CREATE TABLE [dbo].[outbox_messages](
	[id] [bigint] IDENTITY(1,1) NOT NULL,
	[message_type] [nvarchar](160) NOT NULL,
	[payload_json] [nvarchar](max) NOT NULL,
	[occurred_at_utc] [datetime2](6) NOT NULL,
	[available_at_utc] [datetime2](6) NOT NULL,
	[processed_at_utc] [datetime2](6) NULL,
	[retry_count] [int] NOT NULL,
	[last_error] [nvarchar](max) NULL,
	[created_at_utc] [datetime2](6) NOT NULL,
	[updated_at_utc] [datetime2](6) NULL,
	[version_number] [bigint] NOT NULL,
 CONSTRAINT [PK_outbox_messages] PRIMARY KEY CLUSTERED 
(
	[id] ASC
)WITH (PAD_INDEX = OFF, STATISTICS_NORECOMPUTE = OFF, IGNORE_DUP_KEY = OFF, ALLOW_ROW_LOCKS = ON, ALLOW_PAGE_LOCKS = ON, OPTIMIZE_FOR_SEQUENTIAL_KEY = OFF) ON [PRIMARY]
) ON [PRIMARY] TEXTIMAGE_ON [PRIMARY]
GO
/****** Object:  Table [dbo].[payment_method_catalog]    Script Date: 21/11/2026 01:38:05 م ******/
SET ANSI_NULLS ON
GO
SET QUOTED_IDENTIFIER ON
GO
CREATE TABLE [dbo].[payment_method_catalog](
	[id] [bigint] IDENTITY(1,1) NOT NULL,
	[code] [nvarchar](50) NOT NULL,
	[name] [nvarchar](100) NOT NULL,
	[supported_country_codes_json] [nvarchar](max) NULL,
	[created_at_utc] [datetime2](6) NOT NULL,
	[updated_at_utc] [datetime2](6) NULL,
	[version_number] [bigint] NOT NULL,
	[created_by_user_id] [bigint] NULL,
	[updated_by_user_id] [bigint] NULL,
	[is_active] [bit] NOT NULL,
	[deleted_at_utc] [datetime2](6) NULL,
 CONSTRAINT [PK_payment_method_catalog] PRIMARY KEY CLUSTERED 
(
	[id] ASC
)WITH (PAD_INDEX = OFF, STATISTICS_NORECOMPUTE = OFF, IGNORE_DUP_KEY = OFF, ALLOW_ROW_LOCKS = ON, ALLOW_PAGE_LOCKS = ON, OPTIMIZE_FOR_SEQUENTIAL_KEY = OFF) ON [PRIMARY]
) ON [PRIMARY] TEXTIMAGE_ON [PRIMARY]
GO
/****** Object:  Table [dbo].[payroll_entries]    Script Date: 21/11/2026 01:38:05 م ******/
SET ANSI_NULLS ON
GO
SET QUOTED_IDENTIFIER ON
GO
CREATE TABLE [dbo].[payroll_entries](
	[id] [bigint] IDENTITY(1,1) NOT NULL,
	[salon_id] [bigint] NOT NULL,
	[payroll_period_id] [bigint] NOT NULL,
	[employee_id] [bigint] NOT NULL,
	[employee_code_snapshot] [nvarchar](50) NOT NULL,
	[employee_name_snapshot] [nvarchar](160) NOT NULL,
	[base_salary_amount] [decimal](19, 4) NOT NULL,
	[attendance_deduction_amount] [decimal](19, 4) NOT NULL,
	[commission_amount] [decimal](19, 4) NOT NULL,
	[adjustment_amount] [decimal](19, 4) NOT NULL,
	[gross_amount] [decimal](19, 4) NOT NULL,
	[net_amount] [decimal](19, 4) NOT NULL,
	[scheduled_minutes] [int] NOT NULL,
	[worked_minutes] [int] NOT NULL,
	[absent_days] [int] NOT NULL,
	[status] [nvarchar](30) NOT NULL,
	[notes] [nvarchar](1000) NULL,
	[created_at_utc] [datetime2](6) NOT NULL,
	[updated_at_utc] [datetime2](6) NULL,
	[version_number] [bigint] NOT NULL,
	[created_by_user_id] [bigint] NULL,
	[updated_by_user_id] [bigint] NULL,
 CONSTRAINT [PK_payroll_entries] PRIMARY KEY CLUSTERED 
(
	[id] ASC
)WITH (PAD_INDEX = OFF, STATISTICS_NORECOMPUTE = OFF, IGNORE_DUP_KEY = OFF, ALLOW_ROW_LOCKS = ON, ALLOW_PAGE_LOCKS = ON, OPTIMIZE_FOR_SEQUENTIAL_KEY = OFF) ON [PRIMARY]
) ON [PRIMARY]
GO
/****** Object:  Table [dbo].[payroll_periods]    Script Date: 21/11/2026 01:38:05 م ******/
SET ANSI_NULLS ON
GO
SET QUOTED_IDENTIFIER ON
GO
CREATE TABLE [dbo].[payroll_periods](
	[id] [bigint] IDENTITY(1,1) NOT NULL,
	[salon_id] [bigint] NOT NULL,
	[period_number] [nvarchar](60) NOT NULL,
	[start_date] [date] NOT NULL,
	[end_date] [date] NOT NULL,
	[status] [nvarchar](30) NOT NULL,
	[currency_code_snapshot] [nvarchar](3) NOT NULL,
	[currency_decimal_digits_snapshot] [int] NOT NULL,
	[gross_amount] [decimal](19, 4) NOT NULL,
	[deduction_amount] [decimal](19, 4) NOT NULL,
	[commission_amount] [decimal](19, 4) NOT NULL,
	[net_amount] [decimal](19, 4) NOT NULL,
	[approved_at_utc] [datetime2](6) NULL,
	[approved_by_user_id] [bigint] NULL,
	[paid_at_utc] [datetime2](6) NULL,
	[paid_by_user_id] [bigint] NULL,
	[payment_reference] [nvarchar](160) NULL,
	[notes] [nvarchar](2000) NULL,
	[created_at_utc] [datetime2](6) NOT NULL,
	[updated_at_utc] [datetime2](6) NULL,
	[version_number] [bigint] NOT NULL,
	[created_by_user_id] [bigint] NULL,
	[updated_by_user_id] [bigint] NULL,
 CONSTRAINT [PK_payroll_periods] PRIMARY KEY CLUSTERED 
(
	[id] ASC
)WITH (PAD_INDEX = OFF, STATISTICS_NORECOMPUTE = OFF, IGNORE_DUP_KEY = OFF, ALLOW_ROW_LOCKS = ON, ALLOW_PAGE_LOCKS = ON, OPTIMIZE_FOR_SEQUENTIAL_KEY = OFF) ON [PRIMARY],
 CONSTRAINT [AK_payroll_periods_id_salon_id] UNIQUE NONCLUSTERED 
(
	[id] ASC,
	[salon_id] ASC
)WITH (PAD_INDEX = OFF, STATISTICS_NORECOMPUTE = OFF, IGNORE_DUP_KEY = OFF, ALLOW_ROW_LOCKS = ON, ALLOW_PAGE_LOCKS = ON, OPTIMIZE_FOR_SEQUENTIAL_KEY = OFF) ON [PRIMARY]
) ON [PRIMARY]
GO
/****** Object:  Table [dbo].[permissions]    Script Date: 21/11/2026 01:38:05 م ******/
SET ANSI_NULLS ON
GO
SET QUOTED_IDENTIFIER ON
GO
CREATE TABLE [dbo].[permissions](
	[id] [bigint] IDENTITY(1,1) NOT NULL,
	[code] [nvarchar](160) NOT NULL,
	[name] [nvarchar](160) NOT NULL,
	[module_code] [nvarchar](80) NULL,
	[description] [nvarchar](500) NULL,
	[created_at_utc] [datetime2](6) NOT NULL,
	[updated_at_utc] [datetime2](6) NULL,
	[version_number] [bigint] NOT NULL,
	[created_by_user_id] [bigint] NULL,
	[updated_by_user_id] [bigint] NULL,
	[is_active] [bit] NOT NULL,
	[deleted_at_utc] [datetime2](6) NULL,
 CONSTRAINT [PK_permissions] PRIMARY KEY CLUSTERED 
(
	[id] ASC
)WITH (PAD_INDEX = OFF, STATISTICS_NORECOMPUTE = OFF, IGNORE_DUP_KEY = OFF, ALLOW_ROW_LOCKS = ON, ALLOW_PAGE_LOCKS = ON, OPTIMIZE_FOR_SEQUENTIAL_KEY = OFF) ON [PRIMARY]
) ON [PRIMARY]
GO
/****** Object:  Table [dbo].[pos_held_bills]    Script Date: 21/11/2026 01:38:05 م ******/
SET ANSI_NULLS ON
GO
SET QUOTED_IDENTIFIER ON
GO
CREATE TABLE [dbo].[pos_held_bills](
	[id] [bigint] IDENTITY(1,1) NOT NULL,
	[salon_id] [bigint] NOT NULL,
	[branch_id] [bigint] NOT NULL,
	[label] [nvarchar](200) NOT NULL,
	[schema_version] [int] NOT NULL,
	[draft_json] [nvarchar](max) NOT NULL,
	[context_json] [nvarchar](max) NULL,
	[item_count] [int] NOT NULL,
	[guest_name_snapshot] [nvarchar](200) NULL,
	[guest_mobile_snapshot] [nvarchar](30) NULL,
	[status] [nvarchar](20) NOT NULL,
	[consumed_at_utc] [datetime2](6) NULL,
	[consumed_invoice_id] [bigint] NULL,
	[discarded_at_utc] [datetime2](6) NULL,
	[discarded_by_user_id] [bigint] NULL,
	[created_at_utc] [datetime2](6) NOT NULL,
	[updated_at_utc] [datetime2](6) NULL,
	[version_number] [bigint] NOT NULL,
	[created_by_user_id] [bigint] NULL,
	[updated_by_user_id] [bigint] NULL,
 CONSTRAINT [PK_pos_held_bills] PRIMARY KEY CLUSTERED 
(
	[id] ASC
)WITH (PAD_INDEX = OFF, STATISTICS_NORECOMPUTE = OFF, IGNORE_DUP_KEY = OFF, ALLOW_ROW_LOCKS = ON, ALLOW_PAGE_LOCKS = ON, OPTIMIZE_FOR_SEQUENTIAL_KEY = OFF) ON [PRIMARY]
) ON [PRIMARY] TEXTIMAGE_ON [PRIMARY]
GO
/****** Object:  Table [dbo].[product_barcodes]    Script Date: 21/11/2026 01:38:05 م ******/
SET ANSI_NULLS ON
GO
SET QUOTED_IDENTIFIER ON
GO
CREATE TABLE [dbo].[product_barcodes](
	[id] [bigint] IDENTITY(1,1) NOT NULL,
	[salon_id] [bigint] NOT NULL,
	[product_id] [bigint] NOT NULL,
	[barcode] [nvarchar](80) NOT NULL,
	[barcode_type] [nvarchar](30) NOT NULL,
	[is_primary] [bit] NOT NULL,
	[created_at_utc] [datetime2](6) NOT NULL,
	[updated_at_utc] [datetime2](6) NULL,
	[version_number] [bigint] NOT NULL,
	[created_by_user_id] [bigint] NULL,
	[updated_by_user_id] [bigint] NULL,
	[is_active] [bit] NOT NULL,
	[deleted_at_utc] [datetime2](6) NULL,
 CONSTRAINT [PK_product_barcodes] PRIMARY KEY CLUSTERED 
(
	[id] ASC
)WITH (PAD_INDEX = OFF, STATISTICS_NORECOMPUTE = OFF, IGNORE_DUP_KEY = OFF, ALLOW_ROW_LOCKS = ON, ALLOW_PAGE_LOCKS = ON, OPTIMIZE_FOR_SEQUENTIAL_KEY = OFF) ON [PRIMARY]
) ON [PRIMARY]
GO
/****** Object:  Table [dbo].[products]    Script Date: 21/11/2026 01:38:05 م ******/
SET ANSI_NULLS ON
GO
SET QUOTED_IDENTIFIER ON
GO
CREATE TABLE [dbo].[products](
	[id] [bigint] IDENTITY(1,1) NOT NULL,
	[salon_id] [bigint] NOT NULL,
	[code] [nvarchar](50) NOT NULL,
	[name_english] [nvarchar](160) NOT NULL,
	[name_arabic] [nvarchar](160) NOT NULL,
	[primary_image_url] [nvarchar](500) NULL,
	[gallery_image_urls_json] [nvarchar](4000) NULL,
	[description_english] [nvarchar](1000) NULL,
	[description_arabic] [nvarchar](1000) NULL,
	[brand] [nvarchar](120) NULL,
	[unit_of_measure] [nvarchar](30) NOT NULL,
	[cost_price] [decimal](19, 4) NOT NULL,
	[retail_price] [decimal](19, 4) NOT NULL,
	[display_order] [int] NOT NULL,
	[track_stock] [bit] NOT NULL,
	[created_at_utc] [datetime2](6) NOT NULL,
	[updated_at_utc] [datetime2](6) NULL,
	[version_number] [bigint] NOT NULL,
	[created_by_user_id] [bigint] NULL,
	[updated_by_user_id] [bigint] NULL,
	[is_active] [bit] NOT NULL,
	[deleted_at_utc] [datetime2](6) NULL,
 CONSTRAINT [PK_products] PRIMARY KEY CLUSTERED 
(
	[id] ASC
)WITH (PAD_INDEX = OFF, STATISTICS_NORECOMPUTE = OFF, IGNORE_DUP_KEY = OFF, ALLOW_ROW_LOCKS = ON, ALLOW_PAGE_LOCKS = ON, OPTIMIZE_FOR_SEQUENTIAL_KEY = OFF) ON [PRIMARY],
 CONSTRAINT [AK_products_id_salon_id] UNIQUE NONCLUSTERED 
(
	[id] ASC,
	[salon_id] ASC
)WITH (PAD_INDEX = OFF, STATISTICS_NORECOMPUTE = OFF, IGNORE_DUP_KEY = OFF, ALLOW_ROW_LOCKS = ON, ALLOW_PAGE_LOCKS = ON, OPTIMIZE_FOR_SEQUENTIAL_KEY = OFF) ON [PRIMARY]
) ON [PRIMARY]
GO
/****** Object:  Table [dbo].[purchase_order_lines]    Script Date: 21/11/2026 01:38:05 م ******/
SET ANSI_NULLS ON
GO
SET QUOTED_IDENTIFIER ON
GO
CREATE TABLE [dbo].[purchase_order_lines](
	[id] [bigint] IDENTITY(1,1) NOT NULL,
	[salon_id] [bigint] NOT NULL,
	[purchase_order_id] [bigint] NOT NULL,
	[product_id] [bigint] NOT NULL,
	[product_code_snapshot] [nvarchar](50) NOT NULL,
	[product_name_english_snapshot] [nvarchar](160) NOT NULL,
	[product_name_arabic_snapshot] [nvarchar](160) NOT NULL,
	[unit_of_measure_snapshot] [nvarchar](30) NOT NULL,
	[ordered_quantity] [decimal](19, 4) NOT NULL,
	[received_quantity] [decimal](19, 4) NOT NULL,
	[unit_cost_snapshot] [decimal](19, 4) NOT NULL,
	[discount_amount] [decimal](19, 4) NOT NULL,
	[tax_amount] [decimal](19, 4) NOT NULL,
	[total_amount] [decimal](19, 4) NOT NULL,
	[display_order] [int] NOT NULL,
	[notes] [nvarchar](1000) NULL,
	[created_at_utc] [datetime2](6) NOT NULL,
	[updated_at_utc] [datetime2](6) NULL,
	[version_number] [bigint] NOT NULL,
	[created_by_user_id] [bigint] NULL,
	[updated_by_user_id] [bigint] NULL,
 CONSTRAINT [PK_purchase_order_lines] PRIMARY KEY CLUSTERED 
(
	[id] ASC
)WITH (PAD_INDEX = OFF, STATISTICS_NORECOMPUTE = OFF, IGNORE_DUP_KEY = OFF, ALLOW_ROW_LOCKS = ON, ALLOW_PAGE_LOCKS = ON, OPTIMIZE_FOR_SEQUENTIAL_KEY = OFF) ON [PRIMARY],
 CONSTRAINT [AK_purchase_order_lines_id_salon_id] UNIQUE NONCLUSTERED 
(
	[id] ASC,
	[salon_id] ASC
)WITH (PAD_INDEX = OFF, STATISTICS_NORECOMPUTE = OFF, IGNORE_DUP_KEY = OFF, ALLOW_ROW_LOCKS = ON, ALLOW_PAGE_LOCKS = ON, OPTIMIZE_FOR_SEQUENTIAL_KEY = OFF) ON [PRIMARY],
 CONSTRAINT [AK_purchase_order_lines_id_salon_id_purchase_order_id_product_id] UNIQUE NONCLUSTERED 
(
	[id] ASC,
	[salon_id] ASC,
	[purchase_order_id] ASC,
	[product_id] ASC
)WITH (PAD_INDEX = OFF, STATISTICS_NORECOMPUTE = OFF, IGNORE_DUP_KEY = OFF, ALLOW_ROW_LOCKS = ON, ALLOW_PAGE_LOCKS = ON, OPTIMIZE_FOR_SEQUENTIAL_KEY = OFF) ON [PRIMARY]
) ON [PRIMARY]
GO
/****** Object:  Table [dbo].[purchase_order_status_history]    Script Date: 21/11/2026 01:38:05 م ******/
SET ANSI_NULLS ON
GO
SET QUOTED_IDENTIFIER ON
GO
CREATE TABLE [dbo].[purchase_order_status_history](
	[id] [bigint] IDENTITY(1,1) NOT NULL,
	[salon_id] [bigint] NOT NULL,
	[purchase_order_id] [bigint] NOT NULL,
	[from_status] [nvarchar](30) NULL,
	[to_status] [nvarchar](30) NOT NULL,
	[reason] [nvarchar](1000) NULL,
	[changed_at_utc] [datetime2](6) NOT NULL,
	[changed_by_user_id] [bigint] NULL,
	[branch_id_snapshot] [bigint] NOT NULL,
	[metadata_json] [nvarchar](4000) NULL,
	[created_at_utc] [datetime2](6) NOT NULL,
	[updated_at_utc] [datetime2](6) NULL,
	[version_number] [bigint] NOT NULL,
 CONSTRAINT [PK_purchase_order_status_history] PRIMARY KEY CLUSTERED 
(
	[id] ASC
)WITH (PAD_INDEX = OFF, STATISTICS_NORECOMPUTE = OFF, IGNORE_DUP_KEY = OFF, ALLOW_ROW_LOCKS = ON, ALLOW_PAGE_LOCKS = ON, OPTIMIZE_FOR_SEQUENTIAL_KEY = OFF) ON [PRIMARY]
) ON [PRIMARY]
GO
/****** Object:  Table [dbo].[purchase_orders]    Script Date: 21/11/2026 01:38:05 م ******/
SET ANSI_NULLS ON
GO
SET QUOTED_IDENTIFIER ON
GO
CREATE TABLE [dbo].[purchase_orders](
	[id] [bigint] IDENTITY(1,1) NOT NULL,
	[salon_id] [bigint] NOT NULL,
	[branch_id] [bigint] NOT NULL,
	[supplier_id] [bigint] NOT NULL,
	[purchase_order_number] [nvarchar](60) NULL,
	[status] [nvarchar](30) NOT NULL,
	[supplier_code_snapshot] [nvarchar](50) NOT NULL,
	[supplier_name_english_snapshot] [nvarchar](200) NOT NULL,
	[supplier_name_arabic_snapshot] [nvarchar](200) NOT NULL,
	[supplier_mobile_snapshot] [nvarchar](30) NULL,
	[supplier_tax_registration_snapshot] [nvarchar](80) NULL,
	[currency_code_snapshot] [nvarchar](3) NOT NULL,
	[currency_decimal_digits_snapshot] [int] NOT NULL,
	[time_zone_id_snapshot] [nvarchar](100) NOT NULL,
	[local_order_date] [date] NOT NULL,
	[expected_delivery_date] [date] NULL,
	[subtotal_amount] [decimal](19, 4) NOT NULL,
	[discount_amount] [decimal](19, 4) NOT NULL,
	[tax_amount] [decimal](19, 4) NOT NULL,
	[total_amount] [decimal](19, 4) NOT NULL,
	[notes] [nvarchar](2000) NULL,
	[rejection_reason] [nvarchar](1000) NULL,
	[cancellation_reason] [nvarchar](1000) NULL,
	[close_reason] [nvarchar](1000) NULL,
	[submitted_at_utc] [datetime2](6) NULL,
	[approved_at_utc] [datetime2](6) NULL,
	[rejected_at_utc] [datetime2](6) NULL,
	[cancelled_at_utc] [datetime2](6) NULL,
	[closed_at_utc] [datetime2](6) NULL,
	[created_at_utc] [datetime2](6) NOT NULL,
	[updated_at_utc] [datetime2](6) NULL,
	[version_number] [bigint] NOT NULL,
	[created_by_user_id] [bigint] NULL,
	[updated_by_user_id] [bigint] NULL,
 CONSTRAINT [PK_purchase_orders] PRIMARY KEY CLUSTERED 
(
	[id] ASC
)WITH (PAD_INDEX = OFF, STATISTICS_NORECOMPUTE = OFF, IGNORE_DUP_KEY = OFF, ALLOW_ROW_LOCKS = ON, ALLOW_PAGE_LOCKS = ON, OPTIMIZE_FOR_SEQUENTIAL_KEY = OFF) ON [PRIMARY],
 CONSTRAINT [AK_purchase_orders_id_salon_id] UNIQUE NONCLUSTERED 
(
	[id] ASC,
	[salon_id] ASC
)WITH (PAD_INDEX = OFF, STATISTICS_NORECOMPUTE = OFF, IGNORE_DUP_KEY = OFF, ALLOW_ROW_LOCKS = ON, ALLOW_PAGE_LOCKS = ON, OPTIMIZE_FOR_SEQUENTIAL_KEY = OFF) ON [PRIMARY],
 CONSTRAINT [AK_purchase_orders_id_salon_id_branch_id_supplier_id] UNIQUE NONCLUSTERED 
(
	[id] ASC,
	[salon_id] ASC,
	[branch_id] ASC,
	[supplier_id] ASC
)WITH (PAD_INDEX = OFF, STATISTICS_NORECOMPUTE = OFF, IGNORE_DUP_KEY = OFF, ALLOW_ROW_LOCKS = ON, ALLOW_PAGE_LOCKS = ON, OPTIMIZE_FOR_SEQUENTIAL_KEY = OFF) ON [PRIMARY]
) ON [PRIMARY]
GO
/****** Object:  Table [dbo].[role_permissions]    Script Date: 21/11/2026 01:38:05 م ******/
SET ANSI_NULLS ON
GO
SET QUOTED_IDENTIFIER ON
GO
CREATE TABLE [dbo].[role_permissions](
	[role_id] [bigint] NOT NULL,
	[permission_id] [bigint] NOT NULL,
 CONSTRAINT [PK_role_permissions] PRIMARY KEY CLUSTERED 
(
	[role_id] ASC,
	[permission_id] ASC
)WITH (PAD_INDEX = OFF, STATISTICS_NORECOMPUTE = OFF, IGNORE_DUP_KEY = OFF, ALLOW_ROW_LOCKS = ON, ALLOW_PAGE_LOCKS = ON, OPTIMIZE_FOR_SEQUENTIAL_KEY = OFF) ON [PRIMARY]
) ON [PRIMARY]
GO
/****** Object:  Table [dbo].[roles]    Script Date: 21/11/2026 01:38:05 م ******/
SET ANSI_NULLS ON
GO
SET QUOTED_IDENTIFIER ON
GO
CREATE TABLE [dbo].[roles](
	[id] [bigint] IDENTITY(1,1) NOT NULL,
	[salon_id] [bigint] NOT NULL,
	[code] [nvarchar](80) NOT NULL,
	[name] [nvarchar](120) NOT NULL,
	[description] [nvarchar](500) NULL,
	[created_at_utc] [datetime2](6) NOT NULL,
	[updated_at_utc] [datetime2](6) NULL,
	[version_number] [bigint] NOT NULL,
	[created_by_user_id] [bigint] NULL,
	[updated_by_user_id] [bigint] NULL,
	[is_active] [bit] NOT NULL,
	[deleted_at_utc] [datetime2](6) NULL,
 CONSTRAINT [PK_roles] PRIMARY KEY CLUSTERED 
(
	[id] ASC
)WITH (PAD_INDEX = OFF, STATISTICS_NORECOMPUTE = OFF, IGNORE_DUP_KEY = OFF, ALLOW_ROW_LOCKS = ON, ALLOW_PAGE_LOCKS = ON, OPTIMIZE_FOR_SEQUENTIAL_KEY = OFF) ON [PRIMARY],
 CONSTRAINT [AK_roles_id_salon_id] UNIQUE NONCLUSTERED 
(
	[id] ASC,
	[salon_id] ASC
)WITH (PAD_INDEX = OFF, STATISTICS_NORECOMPUTE = OFF, IGNORE_DUP_KEY = OFF, ALLOW_ROW_LOCKS = ON, ALLOW_PAGE_LOCKS = ON, OPTIMIZE_FOR_SEQUENTIAL_KEY = OFF) ON [PRIMARY]
) ON [PRIMARY]
GO
/****** Object:  Table [dbo].[sales_return_lines]    Script Date: 21/11/2026 01:38:05 م ******/
SET ANSI_NULLS ON
GO
SET QUOTED_IDENTIFIER ON
GO
CREATE TABLE [dbo].[sales_return_lines](
	[id] [bigint] IDENTITY(1,1) NOT NULL,
	[salon_id] [bigint] NOT NULL,
	[branch_id] [bigint] NOT NULL,
	[sales_return_id] [bigint] NOT NULL,
	[invoice_id] [bigint] NOT NULL,
	[invoice_line_id] [bigint] NOT NULL,
	[returned_quantity] [decimal](19, 4) NOT NULL,
	[gross_amount] [decimal](19, 4) NOT NULL,
	[adjustment_amount] [decimal](19, 4) NOT NULL,
	[tax_amount] [decimal](19, 4) NOT NULL,
	[return_total_amount] [decimal](19, 4) NOT NULL,
	[restock_quantity] [decimal](19, 4) NOT NULL,
	[disposition] [nvarchar](30) NOT NULL,
	[reason] [nvarchar](1000) NOT NULL,
	[display_order] [int] NOT NULL,
	[created_at_utc] [datetime2](6) NOT NULL,
	[updated_at_utc] [datetime2](6) NULL,
	[version_number] [bigint] NOT NULL,
	[created_by_user_id] [bigint] NULL,
	[updated_by_user_id] [bigint] NULL,
 CONSTRAINT [PK_sales_return_lines] PRIMARY KEY CLUSTERED 
(
	[id] ASC
)WITH (PAD_INDEX = OFF, STATISTICS_NORECOMPUTE = OFF, IGNORE_DUP_KEY = OFF, ALLOW_ROW_LOCKS = ON, ALLOW_PAGE_LOCKS = ON, OPTIMIZE_FOR_SEQUENTIAL_KEY = OFF) ON [PRIMARY]
) ON [PRIMARY]
GO
/****** Object:  Table [dbo].[sales_return_status_history]    Script Date: 21/11/2026 01:38:05 م ******/
SET ANSI_NULLS ON
GO
SET QUOTED_IDENTIFIER ON
GO
CREATE TABLE [dbo].[sales_return_status_history](
	[id] [bigint] IDENTITY(1,1) NOT NULL,
	[salon_id] [bigint] NOT NULL,
	[branch_id] [bigint] NOT NULL,
	[sales_return_id] [bigint] NOT NULL,
	[from_status] [nvarchar](20) NULL,
	[to_status] [nvarchar](20) NOT NULL,
	[reason] [nvarchar](1000) NULL,
	[changed_at_utc] [datetime2](6) NOT NULL,
	[changed_by_user_id] [bigint] NULL,
	[metadata_json] [nvarchar](4000) NULL,
	[created_at_utc] [datetime2](6) NOT NULL,
	[updated_at_utc] [datetime2](6) NULL,
	[version_number] [bigint] NOT NULL,
 CONSTRAINT [PK_sales_return_status_history] PRIMARY KEY CLUSTERED 
(
	[id] ASC
)WITH (PAD_INDEX = OFF, STATISTICS_NORECOMPUTE = OFF, IGNORE_DUP_KEY = OFF, ALLOW_ROW_LOCKS = ON, ALLOW_PAGE_LOCKS = ON, OPTIMIZE_FOR_SEQUENTIAL_KEY = OFF) ON [PRIMARY]
) ON [PRIMARY]
GO
/****** Object:  Table [dbo].[sales_returns]    Script Date: 21/11/2026 01:38:05 م ******/
SET ANSI_NULLS ON
GO
SET QUOTED_IDENTIFIER ON
GO
CREATE TABLE [dbo].[sales_returns](
	[id] [bigint] IDENTITY(1,1) NOT NULL,
	[salon_id] [bigint] NOT NULL,
	[branch_id] [bigint] NOT NULL,
	[invoice_id] [bigint] NOT NULL,
	[return_number] [nvarchar](60) NOT NULL,
	[local_business_date] [date] NOT NULL,
	[country_code_snapshot] [nvarchar](2) NOT NULL,
	[currency_code_snapshot] [nvarchar](3) NOT NULL,
	[currency_decimal_digits_snapshot] [int] NOT NULL,
	[time_zone_id_snapshot] [nvarchar](100) NOT NULL,
	[status] [nvarchar](20) NOT NULL,
	[gross_amount] [decimal](19, 4) NOT NULL,
	[adjustment_amount] [decimal](19, 4) NOT NULL,
	[tax_amount] [decimal](19, 4) NOT NULL,
	[return_total_amount] [decimal](19, 4) NOT NULL,
	[reason] [nvarchar](1000) NOT NULL,
	[idempotency_key] [nvarchar](160) NULL,
	[request_hash] [nvarchar](64) NULL,
	[posted_at_utc] [datetime2](6) NULL,
	[voided_at_utc] [datetime2](6) NULL,
	[void_reason] [nvarchar](1000) NULL,
	[created_at_utc] [datetime2](6) NOT NULL,
	[updated_at_utc] [datetime2](6) NULL,
	[version_number] [bigint] NOT NULL,
	[created_by_user_id] [bigint] NULL,
	[updated_by_user_id] [bigint] NULL,
 CONSTRAINT [PK_sales_returns] PRIMARY KEY CLUSTERED 
(
	[id] ASC
)WITH (PAD_INDEX = OFF, STATISTICS_NORECOMPUTE = OFF, IGNORE_DUP_KEY = OFF, ALLOW_ROW_LOCKS = ON, ALLOW_PAGE_LOCKS = ON, OPTIMIZE_FOR_SEQUENTIAL_KEY = OFF) ON [PRIMARY],
 CONSTRAINT [AK_sales_returns_id_salon_id] UNIQUE NONCLUSTERED 
(
	[id] ASC,
	[salon_id] ASC
)WITH (PAD_INDEX = OFF, STATISTICS_NORECOMPUTE = OFF, IGNORE_DUP_KEY = OFF, ALLOW_ROW_LOCKS = ON, ALLOW_PAGE_LOCKS = ON, OPTIMIZE_FOR_SEQUENTIAL_KEY = OFF) ON [PRIMARY],
 CONSTRAINT [AK_sales_returns_id_salon_id_branch_id] UNIQUE NONCLUSTERED 
(
	[id] ASC,
	[salon_id] ASC,
	[branch_id] ASC
)WITH (PAD_INDEX = OFF, STATISTICS_NORECOMPUTE = OFF, IGNORE_DUP_KEY = OFF, ALLOW_ROW_LOCKS = ON, ALLOW_PAGE_LOCKS = ON, OPTIMIZE_FOR_SEQUENTIAL_KEY = OFF) ON [PRIMARY],
 CONSTRAINT [AK_sales_returns_id_salon_id_branch_id_invoice_id] UNIQUE NONCLUSTERED 
(
	[id] ASC,
	[salon_id] ASC,
	[branch_id] ASC,
	[invoice_id] ASC
)WITH (PAD_INDEX = OFF, STATISTICS_NORECOMPUTE = OFF, IGNORE_DUP_KEY = OFF, ALLOW_ROW_LOCKS = ON, ALLOW_PAGE_LOCKS = ON, OPTIMIZE_FOR_SEQUENTIAL_KEY = OFF) ON [PRIMARY]
) ON [PRIMARY]
GO
/****** Object:  Table [dbo].[salon_invoices]    Script Date: 21/11/2026 01:38:05 م ******/
SET ANSI_NULLS ON
GO
SET QUOTED_IDENTIFIER ON
GO
CREATE TABLE [dbo].[salon_invoices](
	[id] [bigint] IDENTITY(1,1) NOT NULL,
	[salon_id] [bigint] NOT NULL,
	[branch_id] [bigint] NOT NULL,
	[appointment_id] [bigint] NULL,
	[customer_id] [bigint] NULL,
	[invoice_number] [nvarchar](60) NULL,
	[source] [nvarchar](30) NOT NULL,
	[completion_idempotency_key] [nvarchar](160) NULL,
	[completion_request_hash] [nvarchar](64) NULL,
	[country_code_snapshot] [nvarchar](2) NOT NULL,
	[currency_code_snapshot] [nvarchar](3) NOT NULL,
	[currency_decimal_digits_snapshot] [int] NOT NULL,
	[time_zone_id_snapshot] [nvarchar](100) NOT NULL,
	[cashier_name_snapshot] [nvarchar](200) NULL,
	[salon_name_snapshot] [nvarchar](200) NULL,
	[branch_code_snapshot] [nvarchar](50) NULL,
	[branch_name_snapshot] [nvarchar](200) NULL,
	[branch_phone_snapshot] [nvarchar](30) NULL,
	[branch_email_snapshot] [nvarchar](320) NULL,
	[branch_address_line1_snapshot] [nvarchar](300) NULL,
	[branch_address_line2_snapshot] [nvarchar](300) NULL,
	[branch_locality_snapshot] [nvarchar](160) NULL,
	[branch_administrative_area_snapshot] [nvarchar](160) NULL,
	[branch_postal_code_snapshot] [nvarchar](30) NULL,
	[customer_code_snapshot] [nvarchar](50) NULL,
	[customer_name_snapshot] [nvarchar](200) NULL,
	[customer_mobile_snapshot] [nvarchar](30) NULL,
	[guest_name] [nvarchar](160) NULL,
	[guest_mobile_normalized] [nvarchar](30) NULL,
	[local_business_date] [date] NOT NULL,
	[commercial_status] [nvarchar](30) NOT NULL,
	[settlement_status] [nvarchar](30) NOT NULL,
	[gross_amount] [decimal](19, 4) NOT NULL,
	[line_adjustment_amount] [decimal](19, 4) NOT NULL,
	[invoice_adjustment_amount] [decimal](19, 4) NOT NULL,
	[taxable_amount] [decimal](19, 4) NOT NULL,
	[tax_amount] [decimal](19, 4) NOT NULL,
	[rounding_amount] [decimal](19, 4) NOT NULL,
	[grand_total_amount] [decimal](19, 4) NOT NULL,
	[paid_amount] [decimal](19, 4) NOT NULL,
	[refunded_amount] [decimal](19, 4) NOT NULL,
	[balance_due_amount] [decimal](19, 4) NOT NULL,
	[notes] [nvarchar](2000) NULL,
	[posted_at_utc] [datetime2](6) NULL,
	[voided_at_utc] [datetime2](6) NULL,
	[void_reason] [nvarchar](1000) NULL,
	[created_at_utc] [datetime2](6) NOT NULL,
	[updated_at_utc] [datetime2](6) NULL,
	[version_number] [bigint] NOT NULL,
	[created_by_user_id] [bigint] NULL,
	[updated_by_user_id] [bigint] NULL,
	[pos_no] [int] NOT NULL,
 CONSTRAINT [PK_salon_invoices] PRIMARY KEY CLUSTERED 
(
	[id] ASC
)WITH (PAD_INDEX = OFF, STATISTICS_NORECOMPUTE = OFF, IGNORE_DUP_KEY = OFF, ALLOW_ROW_LOCKS = ON, ALLOW_PAGE_LOCKS = ON, OPTIMIZE_FOR_SEQUENTIAL_KEY = OFF) ON [PRIMARY],
 CONSTRAINT [AK_salon_invoices_id_salon_id] UNIQUE NONCLUSTERED 
(
	[id] ASC,
	[salon_id] ASC
)WITH (PAD_INDEX = OFF, STATISTICS_NORECOMPUTE = OFF, IGNORE_DUP_KEY = OFF, ALLOW_ROW_LOCKS = ON, ALLOW_PAGE_LOCKS = ON, OPTIMIZE_FOR_SEQUENTIAL_KEY = OFF) ON [PRIMARY],
 CONSTRAINT [AK_salon_invoices_id_salon_id_branch_id] UNIQUE NONCLUSTERED 
(
	[id] ASC,
	[salon_id] ASC,
	[branch_id] ASC
)WITH (PAD_INDEX = OFF, STATISTICS_NORECOMPUTE = OFF, IGNORE_DUP_KEY = OFF, ALLOW_ROW_LOCKS = ON, ALLOW_PAGE_LOCKS = ON, OPTIMIZE_FOR_SEQUENTIAL_KEY = OFF) ON [PRIMARY]
) ON [PRIMARY]
GO
/****** Object:  Table [dbo].[salon_languages]    Script Date: 21/11/2026 01:38:05 م ******/
SET ANSI_NULLS ON
GO
SET QUOTED_IDENTIFIER ON
GO
CREATE TABLE [dbo].[salon_languages](
	[salon_id] [bigint] NOT NULL,
	[language_id] [bigint] NOT NULL,
	[is_default] [bit] NOT NULL,
	[is_required] [bit] NOT NULL,
	[is_enabled] [bit] NOT NULL,
 CONSTRAINT [PK_salon_languages] PRIMARY KEY CLUSTERED 
(
	[salon_id] ASC,
	[language_id] ASC
)WITH (PAD_INDEX = OFF, STATISTICS_NORECOMPUTE = OFF, IGNORE_DUP_KEY = OFF, ALLOW_ROW_LOCKS = ON, ALLOW_PAGE_LOCKS = ON, OPTIMIZE_FOR_SEQUENTIAL_KEY = OFF) ON [PRIMARY]
) ON [PRIMARY]
GO
/****** Object:  Table [dbo].[salon_module_entitlements]    Script Date: 21/11/2026 01:38:05 م ******/
SET ANSI_NULLS ON
GO
SET QUOTED_IDENTIFIER ON
GO
CREATE TABLE [dbo].[salon_module_entitlements](
	[id] [bigint] IDENTITY(1,1) NOT NULL,
	[salon_id] [bigint] NOT NULL,
	[module_id] [bigint] NOT NULL,
	[is_allowed] [bit] NOT NULL,
	[starts_at_utc] [datetime2](6) NULL,
	[ends_at_utc] [datetime2](6) NULL,
	[created_at_utc] [datetime2](6) NOT NULL,
	[updated_at_utc] [datetime2](6) NULL,
	[version_number] [bigint] NOT NULL,
	[created_by_user_id] [bigint] NULL,
	[updated_by_user_id] [bigint] NULL,
 CONSTRAINT [PK_salon_module_entitlements] PRIMARY KEY CLUSTERED 
(
	[id] ASC
)WITH (PAD_INDEX = OFF, STATISTICS_NORECOMPUTE = OFF, IGNORE_DUP_KEY = OFF, ALLOW_ROW_LOCKS = ON, ALLOW_PAGE_LOCKS = ON, OPTIMIZE_FOR_SEQUENTIAL_KEY = OFF) ON [PRIMARY]
) ON [PRIMARY]
GO
/****** Object:  Table [dbo].[salon_module_settings]    Script Date: 21/11/2026 01:38:05 م ******/
SET ANSI_NULLS ON
GO
SET QUOTED_IDENTIFIER ON
GO
CREATE TABLE [dbo].[salon_module_settings](
	[id] [bigint] IDENTITY(1,1) NOT NULL,
	[salon_id] [bigint] NOT NULL,
	[module_id] [bigint] NOT NULL,
	[is_enabled] [bit] NOT NULL,
	[created_at_utc] [datetime2](6) NOT NULL,
	[updated_at_utc] [datetime2](6) NULL,
	[version_number] [bigint] NOT NULL,
	[created_by_user_id] [bigint] NULL,
	[updated_by_user_id] [bigint] NULL,
 CONSTRAINT [PK_salon_module_settings] PRIMARY KEY CLUSTERED 
(
	[id] ASC
)WITH (PAD_INDEX = OFF, STATISTICS_NORECOMPUTE = OFF, IGNORE_DUP_KEY = OFF, ALLOW_ROW_LOCKS = ON, ALLOW_PAGE_LOCKS = ON, OPTIMIZE_FOR_SEQUENTIAL_KEY = OFF) ON [PRIMARY]
) ON [PRIMARY]
GO
/****** Object:  Table [dbo].[salon_payment_methods]    Script Date: 21/11/2026 01:38:05 م ******/
SET ANSI_NULLS ON
GO
SET QUOTED_IDENTIFIER ON
GO
CREATE TABLE [dbo].[salon_payment_methods](
	[id] [bigint] IDENTITY(1,1) NOT NULL,
	[salon_id] [bigint] NOT NULL,
	[payment_method_id] [bigint] NOT NULL,
	[display_name] [nvarchar](100) NOT NULL,
	[display_order] [int] NOT NULL,
	[is_enabled] [bit] NOT NULL,
	[provider_code] [nvarchar](80) NULL,
	[secret_reference] [nvarchar](250) NULL,
	[created_at_utc] [datetime2](6) NOT NULL,
	[updated_at_utc] [datetime2](6) NULL,
	[version_number] [bigint] NOT NULL,
	[created_by_user_id] [bigint] NULL,
	[updated_by_user_id] [bigint] NULL,
 CONSTRAINT [PK_salon_payment_methods] PRIMARY KEY CLUSTERED 
(
	[id] ASC
)WITH (PAD_INDEX = OFF, STATISTICS_NORECOMPUTE = OFF, IGNORE_DUP_KEY = OFF, ALLOW_ROW_LOCKS = ON, ALLOW_PAGE_LOCKS = ON, OPTIMIZE_FOR_SEQUENTIAL_KEY = OFF) ON [PRIMARY],
 CONSTRAINT [AK_salon_payment_methods_id_salon_id_payment_method_id] UNIQUE NONCLUSTERED 
(
	[id] ASC,
	[salon_id] ASC,
	[payment_method_id] ASC
)WITH (PAD_INDEX = OFF, STATISTICS_NORECOMPUTE = OFF, IGNORE_DUP_KEY = OFF, ALLOW_ROW_LOCKS = ON, ALLOW_PAGE_LOCKS = ON, OPTIMIZE_FOR_SEQUENTIAL_KEY = OFF) ON [PRIMARY]
) ON [PRIMARY]
GO
/****** Object:  Table [dbo].[salon_setting_values]    Script Date: 21/11/2026 01:38:05 م ******/
SET ANSI_NULLS ON
GO
SET QUOTED_IDENTIFIER ON
GO
CREATE TABLE [dbo].[salon_setting_values](
	[id] [bigint] IDENTITY(1,1) NOT NULL,
	[salon_id] [bigint] NOT NULL,
	[setting_definition_id] [bigint] NOT NULL,
	[value_json] [nvarchar](max) NOT NULL,
	[created_at_utc] [datetime2](6) NOT NULL,
	[updated_at_utc] [datetime2](6) NULL,
	[version_number] [bigint] NOT NULL,
	[created_by_user_id] [bigint] NULL,
	[updated_by_user_id] [bigint] NULL,
 CONSTRAINT [PK_salon_setting_values] PRIMARY KEY CLUSTERED 
(
	[id] ASC
)WITH (PAD_INDEX = OFF, STATISTICS_NORECOMPUTE = OFF, IGNORE_DUP_KEY = OFF, ALLOW_ROW_LOCKS = ON, ALLOW_PAGE_LOCKS = ON, OPTIMIZE_FOR_SEQUENTIAL_KEY = OFF) ON [PRIMARY]
) ON [PRIMARY] TEXTIMAGE_ON [PRIMARY]
GO
/****** Object:  Table [dbo].[salon_settings]    Script Date: 21/11/2026 01:38:05 م ******/
SET ANSI_NULLS ON
GO
SET QUOTED_IDENTIFIER ON
GO
CREATE TABLE [dbo].[salon_settings](
	[id] [bigint] IDENTITY(1,1) NOT NULL,
	[salon_id] [bigint] NOT NULL,
	[country_code] [nvarchar](2) NOT NULL,
	[currency_code] [nvarchar](3) NOT NULL,
	[currency_symbol] [nvarchar](12) NOT NULL,
	[currency_decimal_digits] [int] NOT NULL,
	[time_zone_id] [nvarchar](100) NOT NULL,
	[default_language_code] [nvarchar](10) NOT NULL,
	[date_format] [nvarchar](40) NOT NULL,
	[time_format] [nvarchar](40) NOT NULL,
	[week_start_day] [int] NOT NULL,
	[fiscal_year_start_month] [int] NOT NULL,
	[fiscal_year_start_day] [int] NOT NULL,
	[invoice_rounding_mode] [nvarchar](30) NOT NULL,
	[invoice_rounding_decimal_digits] [int] NOT NULL,
	[is_tax_enabled] [bit] NOT NULL,
	[prices_include_tax] [bit] NOT NULL,
	[created_at_utc] [datetime2](6) NOT NULL,
	[updated_at_utc] [datetime2](6) NULL,
	[version_number] [bigint] NOT NULL,
	[created_by_user_id] [bigint] NULL,
	[updated_by_user_id] [bigint] NULL,
 CONSTRAINT [PK_salon_settings] PRIMARY KEY CLUSTERED 
(
	[id] ASC
)WITH (PAD_INDEX = OFF, STATISTICS_NORECOMPUTE = OFF, IGNORE_DUP_KEY = OFF, ALLOW_ROW_LOCKS = ON, ALLOW_PAGE_LOCKS = ON, OPTIMIZE_FOR_SEQUENTIAL_KEY = OFF) ON [PRIMARY]
) ON [PRIMARY]
GO
/****** Object:  Table [dbo].[salons]    Script Date: 21/11/2026 01:38:05 م ******/
SET ANSI_NULLS ON
GO
SET QUOTED_IDENTIFIER ON
GO
CREATE TABLE [dbo].[salons](
	[id] [bigint] IDENTITY(1,1) NOT NULL,
	[country_profile_id] [bigint] NOT NULL,
	[code] [nvarchar](50) NOT NULL,
	[name] [nvarchar](160) NOT NULL,
	[logo_url] [nvarchar](500) NULL,
	[business_phone] [nvarchar](30) NULL,
	[business_email] [nvarchar](254) NULL,
	[created_at_utc] [datetime2](6) NOT NULL,
	[updated_at_utc] [datetime2](6) NULL,
	[version_number] [bigint] NOT NULL,
	[created_by_user_id] [bigint] NULL,
	[updated_by_user_id] [bigint] NULL,
	[is_active] [bit] NOT NULL,
	[deleted_at_utc] [datetime2](6) NULL,
 CONSTRAINT [PK_salons] PRIMARY KEY CLUSTERED 
(
	[id] ASC
)WITH (PAD_INDEX = OFF, STATISTICS_NORECOMPUTE = OFF, IGNORE_DUP_KEY = OFF, ALLOW_ROW_LOCKS = ON, ALLOW_PAGE_LOCKS = ON, OPTIMIZE_FOR_SEQUENTIAL_KEY = OFF) ON [PRIMARY]
) ON [PRIMARY]
GO
/****** Object:  Table [dbo].[service_categories]    Script Date: 21/11/2026 01:38:05 م ******/
SET ANSI_NULLS ON
GO
SET QUOTED_IDENTIFIER ON
GO
CREATE TABLE [dbo].[service_categories](
	[id] [bigint] IDENTITY(1,1) NOT NULL,
	[salon_id] [bigint] NOT NULL,
	[code] [nvarchar](50) NOT NULL,
	[name_english] [nvarchar](160) NOT NULL,
	[name_arabic] [nvarchar](160) NOT NULL,
	[display_order] [int] NOT NULL,
	[created_at_utc] [datetime2](6) NOT NULL,
	[updated_at_utc] [datetime2](6) NULL,
	[version_number] [bigint] NOT NULL,
	[created_by_user_id] [bigint] NULL,
	[updated_by_user_id] [bigint] NULL,
	[is_active] [bit] NOT NULL,
	[deleted_at_utc] [datetime2](6) NULL,
 CONSTRAINT [PK_service_categories] PRIMARY KEY CLUSTERED 
(
	[id] ASC
)WITH (PAD_INDEX = OFF, STATISTICS_NORECOMPUTE = OFF, IGNORE_DUP_KEY = OFF, ALLOW_ROW_LOCKS = ON, ALLOW_PAGE_LOCKS = ON, OPTIMIZE_FOR_SEQUENTIAL_KEY = OFF) ON [PRIMARY],
 CONSTRAINT [AK_service_categories_id_salon_id] UNIQUE NONCLUSTERED 
(
	[id] ASC,
	[salon_id] ASC
)WITH (PAD_INDEX = OFF, STATISTICS_NORECOMPUTE = OFF, IGNORE_DUP_KEY = OFF, ALLOW_ROW_LOCKS = ON, ALLOW_PAGE_LOCKS = ON, OPTIMIZE_FOR_SEQUENTIAL_KEY = OFF) ON [PRIMARY]
) ON [PRIMARY]
GO
/****** Object:  Table [dbo].[service_package_items]    Script Date: 21/11/2026 01:38:05 م ******/
SET ANSI_NULLS ON
GO
SET QUOTED_IDENTIFIER ON
GO
CREATE TABLE [dbo].[service_package_items](
	[id] [bigint] IDENTITY(1,1) NOT NULL,
	[salon_id] [bigint] NOT NULL,
	[service_package_id] [bigint] NOT NULL,
	[service_id] [bigint] NOT NULL,
	[allowed_quantity] [int] NOT NULL,
	[validity_days_override] [int] NULL,
	[display_order] [int] NOT NULL,
	[created_at_utc] [datetime2](6) NOT NULL,
	[updated_at_utc] [datetime2](6) NULL,
	[version_number] [bigint] NOT NULL,
	[created_by_user_id] [bigint] NULL,
	[updated_by_user_id] [bigint] NULL,
	[is_active] [bit] NOT NULL,
	[deleted_at_utc] [datetime2](6) NULL,
 CONSTRAINT [PK_service_package_items] PRIMARY KEY CLUSTERED 
(
	[id] ASC
)WITH (PAD_INDEX = OFF, STATISTICS_NORECOMPUTE = OFF, IGNORE_DUP_KEY = OFF, ALLOW_ROW_LOCKS = ON, ALLOW_PAGE_LOCKS = ON, OPTIMIZE_FOR_SEQUENTIAL_KEY = OFF) ON [PRIMARY],
 CONSTRAINT [AK_service_package_items_id_salon_id] UNIQUE NONCLUSTERED 
(
	[id] ASC,
	[salon_id] ASC
)WITH (PAD_INDEX = OFF, STATISTICS_NORECOMPUTE = OFF, IGNORE_DUP_KEY = OFF, ALLOW_ROW_LOCKS = ON, ALLOW_PAGE_LOCKS = ON, OPTIMIZE_FOR_SEQUENTIAL_KEY = OFF) ON [PRIMARY],
 CONSTRAINT [AK_service_package_items_id_salon_id_service_package_id] UNIQUE NONCLUSTERED 
(
	[id] ASC,
	[salon_id] ASC,
	[service_package_id] ASC
)WITH (PAD_INDEX = OFF, STATISTICS_NORECOMPUTE = OFF, IGNORE_DUP_KEY = OFF, ALLOW_ROW_LOCKS = ON, ALLOW_PAGE_LOCKS = ON, OPTIMIZE_FOR_SEQUENTIAL_KEY = OFF) ON [PRIMARY],
 CONSTRAINT [AK_service_package_items_id_salon_id_service_package_id_service_id] UNIQUE NONCLUSTERED 
(
	[id] ASC,
	[salon_id] ASC,
	[service_package_id] ASC,
	[service_id] ASC
)WITH (PAD_INDEX = OFF, STATISTICS_NORECOMPUTE = OFF, IGNORE_DUP_KEY = OFF, ALLOW_ROW_LOCKS = ON, ALLOW_PAGE_LOCKS = ON, OPTIMIZE_FOR_SEQUENTIAL_KEY = OFF) ON [PRIMARY]
) ON [PRIMARY]
GO
/****** Object:  Table [dbo].[service_packages]    Script Date: 21/11/2026 01:38:05 م ******/
SET ANSI_NULLS ON
GO
SET QUOTED_IDENTIFIER ON
GO
CREATE TABLE [dbo].[service_packages](
	[id] [bigint] IDENTITY(1,1) NOT NULL,
	[salon_id] [bigint] NOT NULL,
	[code] [nvarchar](50) NOT NULL,
	[name_english] [nvarchar](160) NOT NULL,
	[name_arabic] [nvarchar](160) NOT NULL,
	[banner_image_url] [nvarchar](500) NULL,
	[description_english] [nvarchar](1000) NULL,
	[description_arabic] [nvarchar](1000) NULL,
	[price] [decimal](19, 4) NOT NULL,
	[validity_days] [int] NOT NULL,
	[display_order] [int] NOT NULL,
	[created_at_utc] [datetime2](6) NOT NULL,
	[updated_at_utc] [datetime2](6) NULL,
	[version_number] [bigint] NOT NULL,
	[created_by_user_id] [bigint] NULL,
	[updated_by_user_id] [bigint] NULL,
	[is_active] [bit] NOT NULL,
	[deleted_at_utc] [datetime2](6) NULL,
 CONSTRAINT [PK_service_packages] PRIMARY KEY CLUSTERED 
(
	[id] ASC
)WITH (PAD_INDEX = OFF, STATISTICS_NORECOMPUTE = OFF, IGNORE_DUP_KEY = OFF, ALLOW_ROW_LOCKS = ON, ALLOW_PAGE_LOCKS = ON, OPTIMIZE_FOR_SEQUENTIAL_KEY = OFF) ON [PRIMARY],
 CONSTRAINT [AK_service_packages_id_salon_id] UNIQUE NONCLUSTERED 
(
	[id] ASC,
	[salon_id] ASC
)WITH (PAD_INDEX = OFF, STATISTICS_NORECOMPUTE = OFF, IGNORE_DUP_KEY = OFF, ALLOW_ROW_LOCKS = ON, ALLOW_PAGE_LOCKS = ON, OPTIMIZE_FOR_SEQUENTIAL_KEY = OFF) ON [PRIMARY]
) ON [PRIMARY]
GO
/****** Object:  Table [dbo].[services]    Script Date: 21/11/2026 01:38:05 م ******/
SET ANSI_NULLS ON
GO
SET QUOTED_IDENTIFIER ON
GO
CREATE TABLE [dbo].[services](
	[id] [bigint] IDENTITY(1,1) NOT NULL,
	[salon_id] [bigint] NOT NULL,
	[service_category_id] [bigint] NOT NULL,
	[code] [nvarchar](50) NOT NULL,
	[name_english] [nvarchar](160) NOT NULL,
	[name_arabic] [nvarchar](160) NOT NULL,
	[image_url] [nvarchar](500) NULL,
	[description_english] [nvarchar](1000) NULL,
	[description_arabic] [nvarchar](1000) NULL,
	[duration_minutes] [int] NOT NULL,
	[price] [decimal](19, 4) NOT NULL,
	[display_order] [int] NOT NULL,
	[created_at_utc] [datetime2](6) NOT NULL,
	[updated_at_utc] [datetime2](6) NULL,
	[version_number] [bigint] NOT NULL,
	[created_by_user_id] [bigint] NULL,
	[updated_by_user_id] [bigint] NULL,
	[is_active] [bit] NOT NULL,
	[deleted_at_utc] [datetime2](6) NULL,
 CONSTRAINT [PK_services] PRIMARY KEY CLUSTERED 
(
	[id] ASC
)WITH (PAD_INDEX = OFF, STATISTICS_NORECOMPUTE = OFF, IGNORE_DUP_KEY = OFF, ALLOW_ROW_LOCKS = ON, ALLOW_PAGE_LOCKS = ON, OPTIMIZE_FOR_SEQUENTIAL_KEY = OFF) ON [PRIMARY],
 CONSTRAINT [AK_services_id_salon_id] UNIQUE NONCLUSTERED 
(
	[id] ASC,
	[salon_id] ASC
)WITH (PAD_INDEX = OFF, STATISTICS_NORECOMPUTE = OFF, IGNORE_DUP_KEY = OFF, ALLOW_ROW_LOCKS = ON, ALLOW_PAGE_LOCKS = ON, OPTIMIZE_FOR_SEQUENTIAL_KEY = OFF) ON [PRIMARY]
) ON [PRIMARY]
GO
/****** Object:  Table [dbo].[setting_change_history]    Script Date: 21/11/2026 01:38:05 م ******/
SET ANSI_NULLS ON
GO
SET QUOTED_IDENTIFIER ON
GO
CREATE TABLE [dbo].[setting_change_history](
	[id] [bigint] IDENTITY(1,1) NOT NULL,
	[salon_id] [bigint] NOT NULL,
	[branch_id] [bigint] NULL,
	[changed_by_user_id] [bigint] NULL,
	[setting_key] [nvarchar](160) NOT NULL,
	[old_value_json] [nvarchar](max) NULL,
	[new_value_json] [nvarchar](max) NULL,
	[reason] [nvarchar](500) NULL,
	[ip_address] [nvarchar](64) NULL,
	[created_at_utc] [datetime2](6) NOT NULL,
	[updated_at_utc] [datetime2](6) NULL,
	[version_number] [bigint] NOT NULL,
 CONSTRAINT [PK_setting_change_history] PRIMARY KEY CLUSTERED 
(
	[id] ASC
)WITH (PAD_INDEX = OFF, STATISTICS_NORECOMPUTE = OFF, IGNORE_DUP_KEY = OFF, ALLOW_ROW_LOCKS = ON, ALLOW_PAGE_LOCKS = ON, OPTIMIZE_FOR_SEQUENTIAL_KEY = OFF) ON [PRIMARY]
) ON [PRIMARY] TEXTIMAGE_ON [PRIMARY]
GO
/****** Object:  Table [dbo].[setting_definitions]    Script Date: 21/11/2026 01:38:05 م ******/
SET ANSI_NULLS ON
GO
SET QUOTED_IDENTIFIER ON
GO
CREATE TABLE [dbo].[setting_definitions](
	[id] [bigint] IDENTITY(1,1) NOT NULL,
	[key] [nvarchar](160) NOT NULL,
	[data_type] [nvarchar](30) NOT NULL,
	[default_value_json] [nvarchar](max) NULL,
	[minimum_value] [nvarchar](100) NULL,
	[maximum_value] [nvarchar](100) NULL,
	[allowed_values_json] [nvarchar](max) NULL,
	[is_branch_overridable] [bit] NOT NULL,
	[required_permission_code] [nvarchar](160) NULL,
	[created_at_utc] [datetime2](6) NOT NULL,
	[updated_at_utc] [datetime2](6) NULL,
	[version_number] [bigint] NOT NULL,
	[created_by_user_id] [bigint] NULL,
	[updated_by_user_id] [bigint] NULL,
	[is_active] [bit] NOT NULL,
	[deleted_at_utc] [datetime2](6) NULL,
 CONSTRAINT [PK_setting_definitions] PRIMARY KEY CLUSTERED 
(
	[id] ASC
)WITH (PAD_INDEX = OFF, STATISTICS_NORECOMPUTE = OFF, IGNORE_DUP_KEY = OFF, ALLOW_ROW_LOCKS = ON, ALLOW_PAGE_LOCKS = ON, OPTIMIZE_FOR_SEQUENTIAL_KEY = OFF) ON [PRIMARY]
) ON [PRIMARY] TEXTIMAGE_ON [PRIMARY]
GO
/****** Object:  Table [dbo].[stock_movements]    Script Date: 21/11/2026 01:38:05 م ******/
SET ANSI_NULLS ON
GO
SET QUOTED_IDENTIFIER ON
GO
CREATE TABLE [dbo].[stock_movements](
	[id] [bigint] IDENTITY(1,1) NOT NULL,
	[salon_id] [bigint] NOT NULL,
	[branch_id] [bigint] NOT NULL,
	[stock_transaction_id] [bigint] NOT NULL,
	[product_id] [bigint] NOT NULL,
	[source_line_id] [bigint] NULL,
	[quantity_delta] [decimal](19, 4) NOT NULL,
	[quantity_before] [decimal](19, 4) NOT NULL,
	[quantity_after] [decimal](19, 4) NOT NULL,
	[unit_cost_snapshot] [decimal](19, 4) NOT NULL,
	[average_cost_before] [decimal](19, 4) NOT NULL,
	[average_cost_after] [decimal](19, 4) NOT NULL,
	[occurred_at_utc] [datetime2](6) NOT NULL,
	[created_at_utc] [datetime2](6) NOT NULL,
	[updated_at_utc] [datetime2](6) NULL,
	[version_number] [bigint] NOT NULL,
 CONSTRAINT [PK_stock_movements] PRIMARY KEY CLUSTERED 
(
	[id] ASC
)WITH (PAD_INDEX = OFF, STATISTICS_NORECOMPUTE = OFF, IGNORE_DUP_KEY = OFF, ALLOW_ROW_LOCKS = ON, ALLOW_PAGE_LOCKS = ON, OPTIMIZE_FOR_SEQUENTIAL_KEY = OFF) ON [PRIMARY]
) ON [PRIMARY]
GO
/****** Object:  Table [dbo].[stock_transactions]    Script Date: 21/11/2026 01:38:05 م ******/
SET ANSI_NULLS ON
GO
SET QUOTED_IDENTIFIER ON
GO
CREATE TABLE [dbo].[stock_transactions](
	[id] [bigint] IDENTITY(1,1) NOT NULL,
	[salon_id] [bigint] NOT NULL,
	[branch_id] [bigint] NOT NULL,
	[transaction_number] [nvarchar](60) NOT NULL,
	[transaction_type] [nvarchar](40) NOT NULL,
	[local_business_date] [date] NOT NULL,
	[time_zone_id_snapshot] [nvarchar](100) NOT NULL,
	[source_reference_type] [nvarchar](40) NOT NULL,
	[source_reference_id] [bigint] NULL,
	[source_reference_number] [nvarchar](100) NULL,
	[reverses_transaction_id] [bigint] NULL,
	[reason] [nvarchar](1000) NULL,
	[idempotency_key] [nvarchar](160) NULL,
	[posted_at_utc] [datetime2](6) NOT NULL,
	[posted_by_user_id] [bigint] NULL,
	[created_at_utc] [datetime2](6) NOT NULL,
	[updated_at_utc] [datetime2](6) NULL,
	[version_number] [bigint] NOT NULL,
	[created_by_user_id] [bigint] NULL,
	[updated_by_user_id] [bigint] NULL,
 CONSTRAINT [PK_stock_transactions] PRIMARY KEY CLUSTERED 
(
	[id] ASC
)WITH (PAD_INDEX = OFF, STATISTICS_NORECOMPUTE = OFF, IGNORE_DUP_KEY = OFF, ALLOW_ROW_LOCKS = ON, ALLOW_PAGE_LOCKS = ON, OPTIMIZE_FOR_SEQUENTIAL_KEY = OFF) ON [PRIMARY],
 CONSTRAINT [AK_stock_transactions_id_salon_id] UNIQUE NONCLUSTERED 
(
	[id] ASC,
	[salon_id] ASC
)WITH (PAD_INDEX = OFF, STATISTICS_NORECOMPUTE = OFF, IGNORE_DUP_KEY = OFF, ALLOW_ROW_LOCKS = ON, ALLOW_PAGE_LOCKS = ON, OPTIMIZE_FOR_SEQUENTIAL_KEY = OFF) ON [PRIMARY],
 CONSTRAINT [AK_stock_transactions_id_salon_id_branch_id] UNIQUE NONCLUSTERED 
(
	[id] ASC,
	[salon_id] ASC,
	[branch_id] ASC
)WITH (PAD_INDEX = OFF, STATISTICS_NORECOMPUTE = OFF, IGNORE_DUP_KEY = OFF, ALLOW_ROW_LOCKS = ON, ALLOW_PAGE_LOCKS = ON, OPTIMIZE_FOR_SEQUENTIAL_KEY = OFF) ON [PRIMARY]
) ON [PRIMARY]
GO
/****** Object:  Table [dbo].[suppliers]    Script Date: 21/11/2026 01:38:05 م ******/
SET ANSI_NULLS ON
GO
SET QUOTED_IDENTIFIER ON
GO
CREATE TABLE [dbo].[suppliers](
	[id] [bigint] IDENTITY(1,1) NOT NULL,
	[salon_id] [bigint] NOT NULL,
	[code] [nvarchar](50) NOT NULL,
	[name_english] [nvarchar](200) NOT NULL,
	[name_arabic] [nvarchar](200) NOT NULL,
	[contact_person] [nvarchar](160) NULL,
	[mobile_normalized] [nvarchar](30) NULL,
	[email_normalized] [nvarchar](254) NULL,
	[tax_registration_number] [nvarchar](80) NULL,
	[address_english] [nvarchar](1000) NULL,
	[address_arabic] [nvarchar](1000) NULL,
	[payment_terms_days] [int] NOT NULL,
	[notes] [nvarchar](2000) NULL,
	[created_at_utc] [datetime2](6) NOT NULL,
	[updated_at_utc] [datetime2](6) NULL,
	[version_number] [bigint] NOT NULL,
	[created_by_user_id] [bigint] NULL,
	[updated_by_user_id] [bigint] NULL,
	[is_active] [bit] NOT NULL,
	[deleted_at_utc] [datetime2](6) NULL,
 CONSTRAINT [PK_suppliers] PRIMARY KEY CLUSTERED 
(
	[id] ASC
)WITH (PAD_INDEX = OFF, STATISTICS_NORECOMPUTE = OFF, IGNORE_DUP_KEY = OFF, ALLOW_ROW_LOCKS = ON, ALLOW_PAGE_LOCKS = ON, OPTIMIZE_FOR_SEQUENTIAL_KEY = OFF) ON [PRIMARY],
 CONSTRAINT [AK_suppliers_id_salon_id] UNIQUE NONCLUSTERED 
(
	[id] ASC,
	[salon_id] ASC
)WITH (PAD_INDEX = OFF, STATISTICS_NORECOMPUTE = OFF, IGNORE_DUP_KEY = OFF, ALLOW_ROW_LOCKS = ON, ALLOW_PAGE_LOCKS = ON, OPTIMIZE_FOR_SEQUENTIAL_KEY = OFF) ON [PRIMARY]
) ON [PRIMARY]
GO
/****** Object:  Table [dbo].[tax_components]    Script Date: 21/11/2026 01:38:05 م ******/
SET ANSI_NULLS ON
GO
SET QUOTED_IDENTIFIER ON
GO
CREATE TABLE [dbo].[tax_components](
	[id] [bigint] IDENTITY(1,1) NOT NULL,
	[tax_scheme_id] [bigint] NOT NULL,
	[code] [nvarchar](50) NOT NULL,
	[name] [nvarchar](120) NOT NULL,
	[calculation_order] [int] NOT NULL,
	[created_at_utc] [datetime2](6) NOT NULL,
	[updated_at_utc] [datetime2](6) NULL,
	[version_number] [bigint] NOT NULL,
	[created_by_user_id] [bigint] NULL,
	[updated_by_user_id] [bigint] NULL,
	[is_active] [bit] NOT NULL,
	[deleted_at_utc] [datetime2](6) NULL,
 CONSTRAINT [PK_tax_components] PRIMARY KEY CLUSTERED 
(
	[id] ASC
)WITH (PAD_INDEX = OFF, STATISTICS_NORECOMPUTE = OFF, IGNORE_DUP_KEY = OFF, ALLOW_ROW_LOCKS = ON, ALLOW_PAGE_LOCKS = ON, OPTIMIZE_FOR_SEQUENTIAL_KEY = OFF) ON [PRIMARY],
 CONSTRAINT [AK_tax_components_id_tax_scheme_id] UNIQUE NONCLUSTERED 
(
	[id] ASC,
	[tax_scheme_id] ASC
)WITH (PAD_INDEX = OFF, STATISTICS_NORECOMPUTE = OFF, IGNORE_DUP_KEY = OFF, ALLOW_ROW_LOCKS = ON, ALLOW_PAGE_LOCKS = ON, OPTIMIZE_FOR_SEQUENTIAL_KEY = OFF) ON [PRIMARY]
) ON [PRIMARY]
GO
/****** Object:  Table [dbo].[tax_rates]    Script Date: 21/11/2026 01:38:05 م ******/
SET ANSI_NULLS ON
GO
SET QUOTED_IDENTIFIER ON
GO
CREATE TABLE [dbo].[tax_rates](
	[id] [bigint] IDENTITY(1,1) NOT NULL,
	[tax_component_id] [bigint] NOT NULL,
	[branch_id] [bigint] NULL,
	[scope_type] [nvarchar](20) NOT NULL,
	[scope_id] [bigint] NOT NULL,
	[percentage] [decimal](7, 4) NOT NULL,
	[effective_from] [date] NOT NULL,
	[effective_to] [date] NULL,
	[is_enabled] [bit] NOT NULL,
	[created_at_utc] [datetime2](6) NOT NULL,
	[updated_at_utc] [datetime2](6) NULL,
	[version_number] [bigint] NOT NULL,
	[created_by_user_id] [bigint] NULL,
	[updated_by_user_id] [bigint] NULL,
 CONSTRAINT [PK_tax_rates] PRIMARY KEY CLUSTERED 
(
	[id] ASC
)WITH (PAD_INDEX = OFF, STATISTICS_NORECOMPUTE = OFF, IGNORE_DUP_KEY = OFF, ALLOW_ROW_LOCKS = ON, ALLOW_PAGE_LOCKS = ON, OPTIMIZE_FOR_SEQUENTIAL_KEY = OFF) ON [PRIMARY]
) ON [PRIMARY]
GO
/****** Object:  Table [dbo].[tax_schemes]    Script Date: 21/11/2026 01:38:05 م ******/
SET ANSI_NULLS ON
GO
SET QUOTED_IDENTIFIER ON
GO
CREATE TABLE [dbo].[tax_schemes](
	[id] [bigint] IDENTITY(1,1) NOT NULL,
	[salon_id] [bigint] NOT NULL,
	[code] [nvarchar](50) NOT NULL,
	[name] [nvarchar](120) NOT NULL,
	[country_code] [nvarchar](2) NOT NULL,
	[prices_include_tax] [bit] NOT NULL,
	[created_at_utc] [datetime2](6) NOT NULL,
	[updated_at_utc] [datetime2](6) NULL,
	[version_number] [bigint] NOT NULL,
	[created_by_user_id] [bigint] NULL,
	[updated_by_user_id] [bigint] NULL,
	[is_active] [bit] NOT NULL,
	[deleted_at_utc] [datetime2](6) NULL,
 CONSTRAINT [PK_tax_schemes] PRIMARY KEY CLUSTERED 
(
	[id] ASC
)WITH (PAD_INDEX = OFF, STATISTICS_NORECOMPUTE = OFF, IGNORE_DUP_KEY = OFF, ALLOW_ROW_LOCKS = ON, ALLOW_PAGE_LOCKS = ON, OPTIMIZE_FOR_SEQUENTIAL_KEY = OFF) ON [PRIMARY],
 CONSTRAINT [AK_tax_schemes_id_salon_id] UNIQUE NONCLUSTERED 
(
	[id] ASC,
	[salon_id] ASC
)WITH (PAD_INDEX = OFF, STATISTICS_NORECOMPUTE = OFF, IGNORE_DUP_KEY = OFF, ALLOW_ROW_LOCKS = ON, ALLOW_PAGE_LOCKS = ON, OPTIMIZE_FOR_SEQUENTIAL_KEY = OFF) ON [PRIMARY]
) ON [PRIMARY]
GO
/****** Object:  Table [dbo].[user_branch_access]    Script Date: 21/11/2026 01:38:05 م ******/
SET ANSI_NULLS ON
GO
SET QUOTED_IDENTIFIER ON
GO
CREATE TABLE [dbo].[user_branch_access](
	[user_id] [bigint] NOT NULL,
	[branch_id] [bigint] NOT NULL,
	[is_default] [bit] NOT NULL,
	[is_active] [bit] NOT NULL,
 CONSTRAINT [PK_user_branch_access] PRIMARY KEY CLUSTERED 
(
	[user_id] ASC,
	[branch_id] ASC
)WITH (PAD_INDEX = OFF, STATISTICS_NORECOMPUTE = OFF, IGNORE_DUP_KEY = OFF, ALLOW_ROW_LOCKS = ON, ALLOW_PAGE_LOCKS = ON, OPTIMIZE_FOR_SEQUENTIAL_KEY = OFF) ON [PRIMARY]
) ON [PRIMARY]
GO
/****** Object:  Table [dbo].[user_role_assignments]    Script Date: 21/11/2026 01:38:05 م ******/
SET ANSI_NULLS ON
GO
SET QUOTED_IDENTIFIER ON
GO
CREATE TABLE [dbo].[user_role_assignments](
	[id] [bigint] IDENTITY(1,1) NOT NULL,
	[user_id] [bigint] NOT NULL,
	[role_id] [bigint] NOT NULL,
	[salon_id] [bigint] NOT NULL,
	[branch_id] [bigint] NULL,
	[scope_type] [nvarchar](20) NOT NULL,
	[scope_id] [bigint] NOT NULL,
	[is_active] [bit] NOT NULL,
	[created_at_utc] [datetime2](6) NOT NULL,
	[updated_at_utc] [datetime2](6) NULL,
	[version_number] [bigint] NOT NULL,
	[created_by_user_id] [bigint] NULL,
	[updated_by_user_id] [bigint] NULL,
 CONSTRAINT [PK_user_role_assignments] PRIMARY KEY CLUSTERED 
(
	[id] ASC
)WITH (PAD_INDEX = OFF, STATISTICS_NORECOMPUTE = OFF, IGNORE_DUP_KEY = OFF, ALLOW_ROW_LOCKS = ON, ALLOW_PAGE_LOCKS = ON, OPTIMIZE_FOR_SEQUENTIAL_KEY = OFF) ON [PRIMARY]
) ON [PRIMARY]
GO
/****** Object:  Index [IX_app_users_employee_id_salon_id]    Script Date: 21/11/2026 01:38:05 م ******/
CREATE NONCLUSTERED INDEX [IX_app_users_employee_id_salon_id] ON [dbo].[app_users]
(
	[employee_id] ASC,
	[salon_id] ASC
)WITH (PAD_INDEX = OFF, STATISTICS_NORECOMPUTE = OFF, SORT_IN_TEMPDB = OFF, DROP_EXISTING = OFF, ONLINE = OFF, ALLOW_ROW_LOCKS = ON, ALLOW_PAGE_LOCKS = ON, OPTIMIZE_FOR_SEQUENTIAL_KEY = OFF) ON [PRIMARY]
GO
/****** Object:  Index [IX_app_users_is_active_deleted_at_utc]    Script Date: 21/11/2026 01:38:05 م ******/
CREATE NONCLUSTERED INDEX [IX_app_users_is_active_deleted_at_utc] ON [dbo].[app_users]
(
	[is_active] ASC,
	[deleted_at_utc] ASC
)WITH (PAD_INDEX = OFF, STATISTICS_NORECOMPUTE = OFF, SORT_IN_TEMPDB = OFF, DROP_EXISTING = OFF, ONLINE = OFF, ALLOW_ROW_LOCKS = ON, ALLOW_PAGE_LOCKS = ON, OPTIMIZE_FOR_SEQUENTIAL_KEY = OFF) ON [PRIMARY]
GO
/****** Object:  Index [IX_app_users_salon_id_customer_id]    Script Date: 21/11/2026 01:38:05 م ******/
CREATE UNIQUE NONCLUSTERED INDEX [IX_app_users_salon_id_customer_id] ON [dbo].[app_users]
(
	[salon_id] ASC,
	[customer_id] ASC
)
WHERE ([customer_id] IS NOT NULL)
WITH (PAD_INDEX = OFF, STATISTICS_NORECOMPUTE = OFF, SORT_IN_TEMPDB = OFF, IGNORE_DUP_KEY = OFF, DROP_EXISTING = OFF, ONLINE = OFF, ALLOW_ROW_LOCKS = ON, ALLOW_PAGE_LOCKS = ON, OPTIMIZE_FOR_SEQUENTIAL_KEY = OFF) ON [PRIMARY]
GO
SET ANSI_PADDING ON
GO
/****** Object:  Index [IX_app_users_salon_id_email_normalized]    Script Date: 21/11/2026 01:38:05 م ******/
CREATE UNIQUE NONCLUSTERED INDEX [IX_app_users_salon_id_email_normalized] ON [dbo].[app_users]
(
	[salon_id] ASC,
	[email_normalized] ASC
)
WHERE ([email_normalized] IS NOT NULL)
WITH (PAD_INDEX = OFF, STATISTICS_NORECOMPUTE = OFF, SORT_IN_TEMPDB = OFF, IGNORE_DUP_KEY = OFF, DROP_EXISTING = OFF, ONLINE = OFF, ALLOW_ROW_LOCKS = ON, ALLOW_PAGE_LOCKS = ON, OPTIMIZE_FOR_SEQUENTIAL_KEY = OFF) ON [PRIMARY]
GO
/****** Object:  Index [IX_app_users_salon_id_employee_id]    Script Date: 21/11/2026 01:38:05 م ******/
CREATE UNIQUE NONCLUSTERED INDEX [IX_app_users_salon_id_employee_id] ON [dbo].[app_users]
(
	[salon_id] ASC,
	[employee_id] ASC
)
WHERE ([employee_id] IS NOT NULL)
WITH (PAD_INDEX = OFF, STATISTICS_NORECOMPUTE = OFF, SORT_IN_TEMPDB = OFF, IGNORE_DUP_KEY = OFF, DROP_EXISTING = OFF, ONLINE = OFF, ALLOW_ROW_LOCKS = ON, ALLOW_PAGE_LOCKS = ON, OPTIMIZE_FOR_SEQUENTIAL_KEY = OFF) ON [PRIMARY]
GO
SET ANSI_PADDING ON
GO
/****** Object:  Index [IX_app_users_salon_id_phone_normalized]    Script Date: 21/11/2026 01:38:05 م ******/
CREATE UNIQUE NONCLUSTERED INDEX [IX_app_users_salon_id_phone_normalized] ON [dbo].[app_users]
(
	[salon_id] ASC,
	[phone_normalized] ASC
)
WHERE ([phone_normalized] IS NOT NULL)
WITH (PAD_INDEX = OFF, STATISTICS_NORECOMPUTE = OFF, SORT_IN_TEMPDB = OFF, IGNORE_DUP_KEY = OFF, DROP_EXISTING = OFF, ONLINE = OFF, ALLOW_ROW_LOCKS = ON, ALLOW_PAGE_LOCKS = ON, OPTIMIZE_FOR_SEQUENTIAL_KEY = OFF) ON [PRIMARY]
GO
/****** Object:  Index [IX_appointment_service_employees_appointment_service_id_is_primary]    Script Date: 21/11/2026 01:38:05 م ******/
CREATE UNIQUE NONCLUSTERED INDEX [IX_appointment_service_employees_appointment_service_id_is_primary] ON [dbo].[appointment_service_employees]
(
	[appointment_service_id] ASC,
	[is_primary] ASC
)
WHERE ([is_primary]=(1) AND [deleted_at_utc] IS NULL)
WITH (PAD_INDEX = OFF, STATISTICS_NORECOMPUTE = OFF, SORT_IN_TEMPDB = OFF, IGNORE_DUP_KEY = OFF, DROP_EXISTING = OFF, ONLINE = OFF, ALLOW_ROW_LOCKS = ON, ALLOW_PAGE_LOCKS = ON, OPTIMIZE_FOR_SEQUENTIAL_KEY = OFF) ON [PRIMARY]
GO
/****** Object:  Index [IX_appointment_service_employees_appointment_service_id_salon_id]    Script Date: 21/11/2026 01:38:05 م ******/
CREATE NONCLUSTERED INDEX [IX_appointment_service_employees_appointment_service_id_salon_id] ON [dbo].[appointment_service_employees]
(
	[appointment_service_id] ASC,
	[salon_id] ASC
)WITH (PAD_INDEX = OFF, STATISTICS_NORECOMPUTE = OFF, SORT_IN_TEMPDB = OFF, DROP_EXISTING = OFF, ONLINE = OFF, ALLOW_ROW_LOCKS = ON, ALLOW_PAGE_LOCKS = ON, OPTIMIZE_FOR_SEQUENTIAL_KEY = OFF) ON [PRIMARY]
GO
/****** Object:  Index [IX_appointment_service_employees_employee_id_salon_id]    Script Date: 21/11/2026 01:38:05 م ******/
CREATE NONCLUSTERED INDEX [IX_appointment_service_employees_employee_id_salon_id] ON [dbo].[appointment_service_employees]
(
	[employee_id] ASC,
	[salon_id] ASC
)WITH (PAD_INDEX = OFF, STATISTICS_NORECOMPUTE = OFF, SORT_IN_TEMPDB = OFF, DROP_EXISTING = OFF, ONLINE = OFF, ALLOW_ROW_LOCKS = ON, ALLOW_PAGE_LOCKS = ON, OPTIMIZE_FOR_SEQUENTIAL_KEY = OFF) ON [PRIMARY]
GO
/****** Object:  Index [IX_appointment_service_employees_salon_id_appointment_service_id_employee_id]    Script Date: 21/11/2026 01:38:05 م ******/
CREATE UNIQUE NONCLUSTERED INDEX [IX_appointment_service_employees_salon_id_appointment_service_id_employee_id] ON [dbo].[appointment_service_employees]
(
	[salon_id] ASC,
	[appointment_service_id] ASC,
	[employee_id] ASC
)
WHERE ([deleted_at_utc] IS NULL)
WITH (PAD_INDEX = OFF, STATISTICS_NORECOMPUTE = OFF, SORT_IN_TEMPDB = OFF, IGNORE_DUP_KEY = OFF, DROP_EXISTING = OFF, ONLINE = OFF, ALLOW_ROW_LOCKS = ON, ALLOW_PAGE_LOCKS = ON, OPTIMIZE_FOR_SEQUENTIAL_KEY = OFF) ON [PRIMARY]
GO
/****** Object:  Index [IX_appointment_service_employees_salon_id_employee_id_assigned_start_at_utc_assigned_end_at_utc]    Script Date: 21/11/2026 01:38:05 م ******/
CREATE NONCLUSTERED INDEX [IX_appointment_service_employees_salon_id_employee_id_assigned_start_at_utc_assigned_end_at_utc] ON [dbo].[appointment_service_employees]
(
	[salon_id] ASC,
	[employee_id] ASC,
	[assigned_start_at_utc] ASC,
	[assigned_end_at_utc] ASC
)WITH (PAD_INDEX = OFF, STATISTICS_NORECOMPUTE = OFF, SORT_IN_TEMPDB = OFF, DROP_EXISTING = OFF, ONLINE = OFF, ALLOW_ROW_LOCKS = ON, ALLOW_PAGE_LOCKS = ON, OPTIMIZE_FOR_SEQUENTIAL_KEY = OFF) ON [PRIMARY]
GO
/****** Object:  Index [IX_appointment_services_appointment_id_salon_id]    Script Date: 21/11/2026 01:38:05 م ******/
CREATE NONCLUSTERED INDEX [IX_appointment_services_appointment_id_salon_id] ON [dbo].[appointment_services]
(
	[appointment_id] ASC,
	[salon_id] ASC
)WITH (PAD_INDEX = OFF, STATISTICS_NORECOMPUTE = OFF, SORT_IN_TEMPDB = OFF, DROP_EXISTING = OFF, ONLINE = OFF, ALLOW_ROW_LOCKS = ON, ALLOW_PAGE_LOCKS = ON, OPTIMIZE_FOR_SEQUENTIAL_KEY = OFF) ON [PRIMARY]
GO
/****** Object:  Index [IX_appointment_services_salon_id_appointment_id_display_order]    Script Date: 21/11/2026 01:38:05 م ******/
CREATE UNIQUE NONCLUSTERED INDEX [IX_appointment_services_salon_id_appointment_id_display_order] ON [dbo].[appointment_services]
(
	[salon_id] ASC,
	[appointment_id] ASC,
	[display_order] ASC
)
WHERE ([deleted_at_utc] IS NULL)
WITH (PAD_INDEX = OFF, STATISTICS_NORECOMPUTE = OFF, SORT_IN_TEMPDB = OFF, IGNORE_DUP_KEY = OFF, DROP_EXISTING = OFF, ONLINE = OFF, ALLOW_ROW_LOCKS = ON, ALLOW_PAGE_LOCKS = ON, OPTIMIZE_FOR_SEQUENTIAL_KEY = OFF) ON [PRIMARY]
GO
/****** Object:  Index [IX_appointment_services_salon_id_service_id]    Script Date: 21/11/2026 01:38:05 م ******/
CREATE NONCLUSTERED INDEX [IX_appointment_services_salon_id_service_id] ON [dbo].[appointment_services]
(
	[salon_id] ASC,
	[service_id] ASC
)WITH (PAD_INDEX = OFF, STATISTICS_NORECOMPUTE = OFF, SORT_IN_TEMPDB = OFF, DROP_EXISTING = OFF, ONLINE = OFF, ALLOW_ROW_LOCKS = ON, ALLOW_PAGE_LOCKS = ON, OPTIMIZE_FOR_SEQUENTIAL_KEY = OFF) ON [PRIMARY]
GO
/****** Object:  Index [IX_appointment_services_service_id_salon_id]    Script Date: 21/11/2026 01:38:05 م ******/
CREATE NONCLUSTERED INDEX [IX_appointment_services_service_id_salon_id] ON [dbo].[appointment_services]
(
	[service_id] ASC,
	[salon_id] ASC
)WITH (PAD_INDEX = OFF, STATISTICS_NORECOMPUTE = OFF, SORT_IN_TEMPDB = OFF, DROP_EXISTING = OFF, ONLINE = OFF, ALLOW_ROW_LOCKS = ON, ALLOW_PAGE_LOCKS = ON, OPTIMIZE_FOR_SEQUENTIAL_KEY = OFF) ON [PRIMARY]
GO
/****** Object:  Index [IX_appointment_status_history_appointment_id_salon_id]    Script Date: 21/11/2026 01:38:05 م ******/
CREATE NONCLUSTERED INDEX [IX_appointment_status_history_appointment_id_salon_id] ON [dbo].[appointment_status_history]
(
	[appointment_id] ASC,
	[salon_id] ASC
)WITH (PAD_INDEX = OFF, STATISTICS_NORECOMPUTE = OFF, SORT_IN_TEMPDB = OFF, DROP_EXISTING = OFF, ONLINE = OFF, ALLOW_ROW_LOCKS = ON, ALLOW_PAGE_LOCKS = ON, OPTIMIZE_FOR_SEQUENTIAL_KEY = OFF) ON [PRIMARY]
GO
/****** Object:  Index [IX_appointment_status_history_salon_id_appointment_id_changed_at_utc]    Script Date: 21/11/2026 01:38:05 م ******/
CREATE NONCLUSTERED INDEX [IX_appointment_status_history_salon_id_appointment_id_changed_at_utc] ON [dbo].[appointment_status_history]
(
	[salon_id] ASC,
	[appointment_id] ASC,
	[changed_at_utc] ASC
)WITH (PAD_INDEX = OFF, STATISTICS_NORECOMPUTE = OFF, SORT_IN_TEMPDB = OFF, DROP_EXISTING = OFF, ONLINE = OFF, ALLOW_ROW_LOCKS = ON, ALLOW_PAGE_LOCKS = ON, OPTIMIZE_FOR_SEQUENTIAL_KEY = OFF) ON [PRIMARY]
GO
/****** Object:  Index [IX_appointments_branch_id_salon_id]    Script Date: 21/11/2026 01:38:05 م ******/
CREATE NONCLUSTERED INDEX [IX_appointments_branch_id_salon_id] ON [dbo].[appointments]
(
	[branch_id] ASC,
	[salon_id] ASC
)WITH (PAD_INDEX = OFF, STATISTICS_NORECOMPUTE = OFF, SORT_IN_TEMPDB = OFF, DROP_EXISTING = OFF, ONLINE = OFF, ALLOW_ROW_LOCKS = ON, ALLOW_PAGE_LOCKS = ON, OPTIMIZE_FOR_SEQUENTIAL_KEY = OFF) ON [PRIMARY]
GO
/****** Object:  Index [IX_appointments_customer_id_salon_id]    Script Date: 21/11/2026 01:38:05 م ******/
CREATE NONCLUSTERED INDEX [IX_appointments_customer_id_salon_id] ON [dbo].[appointments]
(
	[customer_id] ASC,
	[salon_id] ASC
)WITH (PAD_INDEX = OFF, STATISTICS_NORECOMPUTE = OFF, SORT_IN_TEMPDB = OFF, DROP_EXISTING = OFF, ONLINE = OFF, ALLOW_ROW_LOCKS = ON, ALLOW_PAGE_LOCKS = ON, OPTIMIZE_FOR_SEQUENTIAL_KEY = OFF) ON [PRIMARY]
GO
SET ANSI_PADDING ON
GO
/****** Object:  Index [IX_appointments_salon_id_appointment_number]    Script Date: 21/11/2026 01:38:05 م ******/
CREATE UNIQUE NONCLUSTERED INDEX [IX_appointments_salon_id_appointment_number] ON [dbo].[appointments]
(
	[salon_id] ASC,
	[appointment_number] ASC
)
WHERE ([deleted_at_utc] IS NULL)
WITH (PAD_INDEX = OFF, STATISTICS_NORECOMPUTE = OFF, SORT_IN_TEMPDB = OFF, IGNORE_DUP_KEY = OFF, DROP_EXISTING = OFF, ONLINE = OFF, ALLOW_ROW_LOCKS = ON, ALLOW_PAGE_LOCKS = ON, OPTIMIZE_FOR_SEQUENTIAL_KEY = OFF) ON [PRIMARY]
GO
SET ANSI_PADDING ON
GO
/****** Object:  Index [IX_appointments_salon_id_branch_id_local_appointment_date_status]    Script Date: 21/11/2026 01:38:05 م ******/
CREATE NONCLUSTERED INDEX [IX_appointments_salon_id_branch_id_local_appointment_date_status] ON [dbo].[appointments]
(
	[salon_id] ASC,
	[branch_id] ASC,
	[local_appointment_date] ASC,
	[status] ASC
)WITH (PAD_INDEX = OFF, STATISTICS_NORECOMPUTE = OFF, SORT_IN_TEMPDB = OFF, DROP_EXISTING = OFF, ONLINE = OFF, ALLOW_ROW_LOCKS = ON, ALLOW_PAGE_LOCKS = ON, OPTIMIZE_FOR_SEQUENTIAL_KEY = OFF) ON [PRIMARY]
GO
/****** Object:  Index [IX_appointments_salon_id_customer_id_start_at_utc]    Script Date: 21/11/2026 01:38:05 م ******/
CREATE NONCLUSTERED INDEX [IX_appointments_salon_id_customer_id_start_at_utc] ON [dbo].[appointments]
(
	[salon_id] ASC,
	[customer_id] ASC,
	[start_at_utc] ASC
)WITH (PAD_INDEX = OFF, STATISTICS_NORECOMPUTE = OFF, SORT_IN_TEMPDB = OFF, DROP_EXISTING = OFF, ONLINE = OFF, ALLOW_ROW_LOCKS = ON, ALLOW_PAGE_LOCKS = ON, OPTIMIZE_FOR_SEQUENTIAL_KEY = OFF) ON [PRIMARY]
GO
/****** Object:  Index [IX_appointments_salon_id_start_at_utc_end_at_utc]    Script Date: 21/11/2026 01:38:05 م ******/
CREATE NONCLUSTERED INDEX [IX_appointments_salon_id_start_at_utc_end_at_utc] ON [dbo].[appointments]
(
	[salon_id] ASC,
	[start_at_utc] ASC,
	[end_at_utc] ASC
)WITH (PAD_INDEX = OFF, STATISTICS_NORECOMPUTE = OFF, SORT_IN_TEMPDB = OFF, DROP_EXISTING = OFF, ONLINE = OFF, ALLOW_ROW_LOCKS = ON, ALLOW_PAGE_LOCKS = ON, OPTIMIZE_FOR_SEQUENTIAL_KEY = OFF) ON [PRIMARY]
GO
/****** Object:  Index [IX_attendance_records_branch_id_salon_id]    Script Date: 21/11/2026 01:38:05 م ******/
CREATE NONCLUSTERED INDEX [IX_attendance_records_branch_id_salon_id] ON [dbo].[attendance_records]
(
	[branch_id] ASC,
	[salon_id] ASC
)WITH (PAD_INDEX = OFF, STATISTICS_NORECOMPUTE = OFF, SORT_IN_TEMPDB = OFF, DROP_EXISTING = OFF, ONLINE = OFF, ALLOW_ROW_LOCKS = ON, ALLOW_PAGE_LOCKS = ON, OPTIMIZE_FOR_SEQUENTIAL_KEY = OFF) ON [PRIMARY]
GO
/****** Object:  Index [IX_attendance_records_employee_id_salon_id]    Script Date: 21/11/2026 01:38:05 م ******/
CREATE NONCLUSTERED INDEX [IX_attendance_records_employee_id_salon_id] ON [dbo].[attendance_records]
(
	[employee_id] ASC,
	[salon_id] ASC
)WITH (PAD_INDEX = OFF, STATISTICS_NORECOMPUTE = OFF, SORT_IN_TEMPDB = OFF, DROP_EXISTING = OFF, ONLINE = OFF, ALLOW_ROW_LOCKS = ON, ALLOW_PAGE_LOCKS = ON, OPTIMIZE_FOR_SEQUENTIAL_KEY = OFF) ON [PRIMARY]
GO
SET ANSI_PADDING ON
GO
/****** Object:  Index [IX_attendance_records_salon_id_branch_id_local_attendance_date_status]    Script Date: 21/11/2026 01:38:05 م ******/
CREATE NONCLUSTERED INDEX [IX_attendance_records_salon_id_branch_id_local_attendance_date_status] ON [dbo].[attendance_records]
(
	[salon_id] ASC,
	[branch_id] ASC,
	[local_attendance_date] ASC,
	[status] ASC
)WITH (PAD_INDEX = OFF, STATISTICS_NORECOMPUTE = OFF, SORT_IN_TEMPDB = OFF, DROP_EXISTING = OFF, ONLINE = OFF, ALLOW_ROW_LOCKS = ON, ALLOW_PAGE_LOCKS = ON, OPTIMIZE_FOR_SEQUENTIAL_KEY = OFF) ON [PRIMARY]
GO
/****** Object:  Index [IX_attendance_records_salon_id_employee_id_branch_id_local_attendance_date]    Script Date: 21/11/2026 01:38:05 م ******/
CREATE UNIQUE NONCLUSTERED INDEX [IX_attendance_records_salon_id_employee_id_branch_id_local_attendance_date] ON [dbo].[attendance_records]
(
	[salon_id] ASC,
	[employee_id] ASC,
	[branch_id] ASC,
	[local_attendance_date] ASC
)WITH (PAD_INDEX = OFF, STATISTICS_NORECOMPUTE = OFF, SORT_IN_TEMPDB = OFF, IGNORE_DUP_KEY = OFF, DROP_EXISTING = OFF, ONLINE = OFF, ALLOW_ROW_LOCKS = ON, ALLOW_PAGE_LOCKS = ON, OPTIMIZE_FOR_SEQUENTIAL_KEY = OFF) ON [PRIMARY]
GO
SET ANSI_PADDING ON
GO
/****** Object:  Index [IX_audit_logs_entity_name_entity_id]    Script Date: 21/11/2026 01:38:05 م ******/
CREATE NONCLUSTERED INDEX [IX_audit_logs_entity_name_entity_id] ON [dbo].[audit_logs]
(
	[entity_name] ASC,
	[entity_id] ASC
)WITH (PAD_INDEX = OFF, STATISTICS_NORECOMPUTE = OFF, SORT_IN_TEMPDB = OFF, DROP_EXISTING = OFF, ONLINE = OFF, ALLOW_ROW_LOCKS = ON, ALLOW_PAGE_LOCKS = ON, OPTIMIZE_FOR_SEQUENTIAL_KEY = OFF) ON [PRIMARY]
GO
/****** Object:  Index [IX_audit_logs_salon_id_branch_id_created_at_utc]    Script Date: 21/11/2026 01:38:05 م ******/
CREATE NONCLUSTERED INDEX [IX_audit_logs_salon_id_branch_id_created_at_utc] ON [dbo].[audit_logs]
(
	[salon_id] ASC,
	[branch_id] ASC,
	[created_at_utc] ASC
)WITH (PAD_INDEX = OFF, STATISTICS_NORECOMPUTE = OFF, SORT_IN_TEMPDB = OFF, DROP_EXISTING = OFF, ONLINE = OFF, ALLOW_ROW_LOCKS = ON, ALLOW_PAGE_LOCKS = ON, OPTIMIZE_FOR_SEQUENTIAL_KEY = OFF) ON [PRIMARY]
GO
/****** Object:  Index [IX_branch_membership_plans_branch_id_salon_id]    Script Date: 21/11/2026 01:38:05 م ******/
CREATE NONCLUSTERED INDEX [IX_branch_membership_plans_branch_id_salon_id] ON [dbo].[branch_membership_plans]
(
	[branch_id] ASC,
	[salon_id] ASC
)WITH (PAD_INDEX = OFF, STATISTICS_NORECOMPUTE = OFF, SORT_IN_TEMPDB = OFF, DROP_EXISTING = OFF, ONLINE = OFF, ALLOW_ROW_LOCKS = ON, ALLOW_PAGE_LOCKS = ON, OPTIMIZE_FOR_SEQUENTIAL_KEY = OFF) ON [PRIMARY]
GO
/****** Object:  Index [IX_branch_membership_plans_is_active_deleted_at_utc]    Script Date: 21/11/2026 01:38:05 م ******/
CREATE NONCLUSTERED INDEX [IX_branch_membership_plans_is_active_deleted_at_utc] ON [dbo].[branch_membership_plans]
(
	[is_active] ASC,
	[deleted_at_utc] ASC
)WITH (PAD_INDEX = OFF, STATISTICS_NORECOMPUTE = OFF, SORT_IN_TEMPDB = OFF, DROP_EXISTING = OFF, ONLINE = OFF, ALLOW_ROW_LOCKS = ON, ALLOW_PAGE_LOCKS = ON, OPTIMIZE_FOR_SEQUENTIAL_KEY = OFF) ON [PRIMARY]
GO
/****** Object:  Index [IX_branch_membership_plans_membership_plan_id_salon_id]    Script Date: 21/11/2026 01:38:05 م ******/
CREATE NONCLUSTERED INDEX [IX_branch_membership_plans_membership_plan_id_salon_id] ON [dbo].[branch_membership_plans]
(
	[membership_plan_id] ASC,
	[salon_id] ASC
)WITH (PAD_INDEX = OFF, STATISTICS_NORECOMPUTE = OFF, SORT_IN_TEMPDB = OFF, DROP_EXISTING = OFF, ONLINE = OFF, ALLOW_ROW_LOCKS = ON, ALLOW_PAGE_LOCKS = ON, OPTIMIZE_FOR_SEQUENTIAL_KEY = OFF) ON [PRIMARY]
GO
/****** Object:  Index [IX_branch_membership_plans_salon_id_branch_id_membership_plan_id]    Script Date: 21/11/2026 01:38:05 م ******/
CREATE UNIQUE NONCLUSTERED INDEX [IX_branch_membership_plans_salon_id_branch_id_membership_plan_id] ON [dbo].[branch_membership_plans]
(
	[salon_id] ASC,
	[branch_id] ASC,
	[membership_plan_id] ASC
)
WHERE ([deleted_at_utc] IS NULL)
WITH (PAD_INDEX = OFF, STATISTICS_NORECOMPUTE = OFF, SORT_IN_TEMPDB = OFF, IGNORE_DUP_KEY = OFF, DROP_EXISTING = OFF, ONLINE = OFF, ALLOW_ROW_LOCKS = ON, ALLOW_PAGE_LOCKS = ON, OPTIMIZE_FOR_SEQUENTIAL_KEY = OFF) ON [PRIMARY]
GO
/****** Object:  Index [IX_branch_module_overrides_branch_id_module_id]    Script Date: 21/11/2026 01:38:05 م ******/
CREATE UNIQUE NONCLUSTERED INDEX [IX_branch_module_overrides_branch_id_module_id] ON [dbo].[branch_module_overrides]
(
	[branch_id] ASC,
	[module_id] ASC
)WITH (PAD_INDEX = OFF, STATISTICS_NORECOMPUTE = OFF, SORT_IN_TEMPDB = OFF, IGNORE_DUP_KEY = OFF, DROP_EXISTING = OFF, ONLINE = OFF, ALLOW_ROW_LOCKS = ON, ALLOW_PAGE_LOCKS = ON, OPTIMIZE_FOR_SEQUENTIAL_KEY = OFF) ON [PRIMARY]
GO
/****** Object:  Index [IX_branch_module_overrides_module_id]    Script Date: 21/11/2026 01:38:05 م ******/
CREATE NONCLUSTERED INDEX [IX_branch_module_overrides_module_id] ON [dbo].[branch_module_overrides]
(
	[module_id] ASC
)WITH (PAD_INDEX = OFF, STATISTICS_NORECOMPUTE = OFF, SORT_IN_TEMPDB = OFF, DROP_EXISTING = OFF, ONLINE = OFF, ALLOW_ROW_LOCKS = ON, ALLOW_PAGE_LOCKS = ON, OPTIMIZE_FOR_SEQUENTIAL_KEY = OFF) ON [PRIMARY]
GO
/****** Object:  Index [IX_branch_payment_method_overrides_branch_id_payment_method_id]    Script Date: 21/11/2026 01:38:05 م ******/
CREATE UNIQUE NONCLUSTERED INDEX [IX_branch_payment_method_overrides_branch_id_payment_method_id] ON [dbo].[branch_payment_method_overrides]
(
	[branch_id] ASC,
	[payment_method_id] ASC
)WITH (PAD_INDEX = OFF, STATISTICS_NORECOMPUTE = OFF, SORT_IN_TEMPDB = OFF, IGNORE_DUP_KEY = OFF, DROP_EXISTING = OFF, ONLINE = OFF, ALLOW_ROW_LOCKS = ON, ALLOW_PAGE_LOCKS = ON, OPTIMIZE_FOR_SEQUENTIAL_KEY = OFF) ON [PRIMARY]
GO
/****** Object:  Index [IX_branch_payment_method_overrides_payment_method_id]    Script Date: 21/11/2026 01:38:05 م ******/
CREATE NONCLUSTERED INDEX [IX_branch_payment_method_overrides_payment_method_id] ON [dbo].[branch_payment_method_overrides]
(
	[payment_method_id] ASC
)WITH (PAD_INDEX = OFF, STATISTICS_NORECOMPUTE = OFF, SORT_IN_TEMPDB = OFF, DROP_EXISTING = OFF, ONLINE = OFF, ALLOW_ROW_LOCKS = ON, ALLOW_PAGE_LOCKS = ON, OPTIMIZE_FOR_SEQUENTIAL_KEY = OFF) ON [PRIMARY]
GO
/****** Object:  Index [IX_branch_product_settings_branch_id_salon_id]    Script Date: 21/11/2026 01:38:05 م ******/
CREATE NONCLUSTERED INDEX [IX_branch_product_settings_branch_id_salon_id] ON [dbo].[branch_product_settings]
(
	[branch_id] ASC,
	[salon_id] ASC
)WITH (PAD_INDEX = OFF, STATISTICS_NORECOMPUTE = OFF, SORT_IN_TEMPDB = OFF, DROP_EXISTING = OFF, ONLINE = OFF, ALLOW_ROW_LOCKS = ON, ALLOW_PAGE_LOCKS = ON, OPTIMIZE_FOR_SEQUENTIAL_KEY = OFF) ON [PRIMARY]
GO
/****** Object:  Index [IX_branch_product_settings_is_active_deleted_at_utc]    Script Date: 21/11/2026 01:38:05 م ******/
CREATE NONCLUSTERED INDEX [IX_branch_product_settings_is_active_deleted_at_utc] ON [dbo].[branch_product_settings]
(
	[is_active] ASC,
	[deleted_at_utc] ASC
)WITH (PAD_INDEX = OFF, STATISTICS_NORECOMPUTE = OFF, SORT_IN_TEMPDB = OFF, DROP_EXISTING = OFF, ONLINE = OFF, ALLOW_ROW_LOCKS = ON, ALLOW_PAGE_LOCKS = ON, OPTIMIZE_FOR_SEQUENTIAL_KEY = OFF) ON [PRIMARY]
GO
/****** Object:  Index [IX_branch_product_settings_product_id_salon_id]    Script Date: 21/11/2026 01:38:05 م ******/
CREATE NONCLUSTERED INDEX [IX_branch_product_settings_product_id_salon_id] ON [dbo].[branch_product_settings]
(
	[product_id] ASC,
	[salon_id] ASC
)WITH (PAD_INDEX = OFF, STATISTICS_NORECOMPUTE = OFF, SORT_IN_TEMPDB = OFF, DROP_EXISTING = OFF, ONLINE = OFF, ALLOW_ROW_LOCKS = ON, ALLOW_PAGE_LOCKS = ON, OPTIMIZE_FOR_SEQUENTIAL_KEY = OFF) ON [PRIMARY]
GO
/****** Object:  Index [IX_branch_product_settings_salon_id_branch_id_product_id]    Script Date: 21/11/2026 01:38:05 م ******/
CREATE UNIQUE NONCLUSTERED INDEX [IX_branch_product_settings_salon_id_branch_id_product_id] ON [dbo].[branch_product_settings]
(
	[salon_id] ASC,
	[branch_id] ASC,
	[product_id] ASC
)
WHERE ([deleted_at_utc] IS NULL)
WITH (PAD_INDEX = OFF, STATISTICS_NORECOMPUTE = OFF, SORT_IN_TEMPDB = OFF, IGNORE_DUP_KEY = OFF, DROP_EXISTING = OFF, ONLINE = OFF, ALLOW_ROW_LOCKS = ON, ALLOW_PAGE_LOCKS = ON, OPTIMIZE_FOR_SEQUENTIAL_KEY = OFF) ON [PRIMARY]
GO
/****** Object:  Index [IX_branch_service_availability_branch_id_salon_id]    Script Date: 21/11/2026 01:38:05 م ******/
CREATE NONCLUSTERED INDEX [IX_branch_service_availability_branch_id_salon_id] ON [dbo].[branch_service_availability]
(
	[branch_id] ASC,
	[salon_id] ASC
)WITH (PAD_INDEX = OFF, STATISTICS_NORECOMPUTE = OFF, SORT_IN_TEMPDB = OFF, DROP_EXISTING = OFF, ONLINE = OFF, ALLOW_ROW_LOCKS = ON, ALLOW_PAGE_LOCKS = ON, OPTIMIZE_FOR_SEQUENTIAL_KEY = OFF) ON [PRIMARY]
GO
/****** Object:  Index [IX_branch_service_availability_is_active_deleted_at_utc]    Script Date: 21/11/2026 01:38:05 م ******/
CREATE NONCLUSTERED INDEX [IX_branch_service_availability_is_active_deleted_at_utc] ON [dbo].[branch_service_availability]
(
	[is_active] ASC,
	[deleted_at_utc] ASC
)WITH (PAD_INDEX = OFF, STATISTICS_NORECOMPUTE = OFF, SORT_IN_TEMPDB = OFF, DROP_EXISTING = OFF, ONLINE = OFF, ALLOW_ROW_LOCKS = ON, ALLOW_PAGE_LOCKS = ON, OPTIMIZE_FOR_SEQUENTIAL_KEY = OFF) ON [PRIMARY]
GO
/****** Object:  Index [IX_branch_service_availability_salon_id_branch_id_service_id]    Script Date: 21/11/2026 01:38:05 م ******/
CREATE UNIQUE NONCLUSTERED INDEX [IX_branch_service_availability_salon_id_branch_id_service_id] ON [dbo].[branch_service_availability]
(
	[salon_id] ASC,
	[branch_id] ASC,
	[service_id] ASC
)
WHERE ([deleted_at_utc] IS NULL)
WITH (PAD_INDEX = OFF, STATISTICS_NORECOMPUTE = OFF, SORT_IN_TEMPDB = OFF, IGNORE_DUP_KEY = OFF, DROP_EXISTING = OFF, ONLINE = OFF, ALLOW_ROW_LOCKS = ON, ALLOW_PAGE_LOCKS = ON, OPTIMIZE_FOR_SEQUENTIAL_KEY = OFF) ON [PRIMARY]
GO
/****** Object:  Index [IX_branch_service_availability_service_id_salon_id]    Script Date: 21/11/2026 01:38:05 م ******/
CREATE NONCLUSTERED INDEX [IX_branch_service_availability_service_id_salon_id] ON [dbo].[branch_service_availability]
(
	[service_id] ASC,
	[salon_id] ASC
)WITH (PAD_INDEX = OFF, STATISTICS_NORECOMPUTE = OFF, SORT_IN_TEMPDB = OFF, DROP_EXISTING = OFF, ONLINE = OFF, ALLOW_ROW_LOCKS = ON, ALLOW_PAGE_LOCKS = ON, OPTIMIZE_FOR_SEQUENTIAL_KEY = OFF) ON [PRIMARY]
GO
/****** Object:  Index [IX_branch_service_packages_branch_id_salon_id]    Script Date: 21/11/2026 01:38:05 م ******/
CREATE NONCLUSTERED INDEX [IX_branch_service_packages_branch_id_salon_id] ON [dbo].[branch_service_packages]
(
	[branch_id] ASC,
	[salon_id] ASC
)WITH (PAD_INDEX = OFF, STATISTICS_NORECOMPUTE = OFF, SORT_IN_TEMPDB = OFF, DROP_EXISTING = OFF, ONLINE = OFF, ALLOW_ROW_LOCKS = ON, ALLOW_PAGE_LOCKS = ON, OPTIMIZE_FOR_SEQUENTIAL_KEY = OFF) ON [PRIMARY]
GO
/****** Object:  Index [IX_branch_service_packages_is_active_deleted_at_utc]    Script Date: 21/11/2026 01:38:05 م ******/
CREATE NONCLUSTERED INDEX [IX_branch_service_packages_is_active_deleted_at_utc] ON [dbo].[branch_service_packages]
(
	[is_active] ASC,
	[deleted_at_utc] ASC
)WITH (PAD_INDEX = OFF, STATISTICS_NORECOMPUTE = OFF, SORT_IN_TEMPDB = OFF, DROP_EXISTING = OFF, ONLINE = OFF, ALLOW_ROW_LOCKS = ON, ALLOW_PAGE_LOCKS = ON, OPTIMIZE_FOR_SEQUENTIAL_KEY = OFF) ON [PRIMARY]
GO
/****** Object:  Index [IX_branch_service_packages_salon_id_branch_id_service_package_id]    Script Date: 21/11/2026 01:38:05 م ******/
CREATE UNIQUE NONCLUSTERED INDEX [IX_branch_service_packages_salon_id_branch_id_service_package_id] ON [dbo].[branch_service_packages]
(
	[salon_id] ASC,
	[branch_id] ASC,
	[service_package_id] ASC
)
WHERE ([deleted_at_utc] IS NULL)
WITH (PAD_INDEX = OFF, STATISTICS_NORECOMPUTE = OFF, SORT_IN_TEMPDB = OFF, IGNORE_DUP_KEY = OFF, DROP_EXISTING = OFF, ONLINE = OFF, ALLOW_ROW_LOCKS = ON, ALLOW_PAGE_LOCKS = ON, OPTIMIZE_FOR_SEQUENTIAL_KEY = OFF) ON [PRIMARY]
GO
/****** Object:  Index [IX_branch_service_packages_service_package_id_salon_id]    Script Date: 21/11/2026 01:38:05 م ******/
CREATE NONCLUSTERED INDEX [IX_branch_service_packages_service_package_id_salon_id] ON [dbo].[branch_service_packages]
(
	[service_package_id] ASC,
	[salon_id] ASC
)WITH (PAD_INDEX = OFF, STATISTICS_NORECOMPUTE = OFF, SORT_IN_TEMPDB = OFF, DROP_EXISTING = OFF, ONLINE = OFF, ALLOW_ROW_LOCKS = ON, ALLOW_PAGE_LOCKS = ON, OPTIMIZE_FOR_SEQUENTIAL_KEY = OFF) ON [PRIMARY]
GO
/****** Object:  Index [IX_branch_service_price_overrides_branch_id_salon_id]    Script Date: 21/11/2026 01:38:05 م ******/
CREATE NONCLUSTERED INDEX [IX_branch_service_price_overrides_branch_id_salon_id] ON [dbo].[branch_service_price_overrides]
(
	[branch_id] ASC,
	[salon_id] ASC
)WITH (PAD_INDEX = OFF, STATISTICS_NORECOMPUTE = OFF, SORT_IN_TEMPDB = OFF, DROP_EXISTING = OFF, ONLINE = OFF, ALLOW_ROW_LOCKS = ON, ALLOW_PAGE_LOCKS = ON, OPTIMIZE_FOR_SEQUENTIAL_KEY = OFF) ON [PRIMARY]
GO
/****** Object:  Index [IX_branch_service_price_overrides_is_active_deleted_at_utc]    Script Date: 21/11/2026 01:38:05 م ******/
CREATE NONCLUSTERED INDEX [IX_branch_service_price_overrides_is_active_deleted_at_utc] ON [dbo].[branch_service_price_overrides]
(
	[is_active] ASC,
	[deleted_at_utc] ASC
)WITH (PAD_INDEX = OFF, STATISTICS_NORECOMPUTE = OFF, SORT_IN_TEMPDB = OFF, DROP_EXISTING = OFF, ONLINE = OFF, ALLOW_ROW_LOCKS = ON, ALLOW_PAGE_LOCKS = ON, OPTIMIZE_FOR_SEQUENTIAL_KEY = OFF) ON [PRIMARY]
GO
/****** Object:  Index [IX_branch_service_price_overrides_salon_id_branch_id_service_id_effective_from]    Script Date: 21/11/2026 01:38:05 م ******/
CREATE UNIQUE NONCLUSTERED INDEX [IX_branch_service_price_overrides_salon_id_branch_id_service_id_effective_from] ON [dbo].[branch_service_price_overrides]
(
	[salon_id] ASC,
	[branch_id] ASC,
	[service_id] ASC,
	[effective_from] ASC
)
WHERE ([deleted_at_utc] IS NULL)
WITH (PAD_INDEX = OFF, STATISTICS_NORECOMPUTE = OFF, SORT_IN_TEMPDB = OFF, IGNORE_DUP_KEY = OFF, DROP_EXISTING = OFF, ONLINE = OFF, ALLOW_ROW_LOCKS = ON, ALLOW_PAGE_LOCKS = ON, OPTIMIZE_FOR_SEQUENTIAL_KEY = OFF) ON [PRIMARY]
GO
/****** Object:  Index [IX_branch_service_price_overrides_salon_id_branch_id_service_id_effective_to]    Script Date: 21/11/2026 01:38:05 م ******/
CREATE NONCLUSTERED INDEX [IX_branch_service_price_overrides_salon_id_branch_id_service_id_effective_to] ON [dbo].[branch_service_price_overrides]
(
	[salon_id] ASC,
	[branch_id] ASC,
	[service_id] ASC,
	[effective_to] ASC
)WITH (PAD_INDEX = OFF, STATISTICS_NORECOMPUTE = OFF, SORT_IN_TEMPDB = OFF, DROP_EXISTING = OFF, ONLINE = OFF, ALLOW_ROW_LOCKS = ON, ALLOW_PAGE_LOCKS = ON, OPTIMIZE_FOR_SEQUENTIAL_KEY = OFF) ON [PRIMARY]
GO
/****** Object:  Index [IX_branch_service_price_overrides_service_id_salon_id]    Script Date: 21/11/2026 01:38:05 م ******/
CREATE NONCLUSTERED INDEX [IX_branch_service_price_overrides_service_id_salon_id] ON [dbo].[branch_service_price_overrides]
(
	[service_id] ASC,
	[salon_id] ASC
)WITH (PAD_INDEX = OFF, STATISTICS_NORECOMPUTE = OFF, SORT_IN_TEMPDB = OFF, DROP_EXISTING = OFF, ONLINE = OFF, ALLOW_ROW_LOCKS = ON, ALLOW_PAGE_LOCKS = ON, OPTIMIZE_FOR_SEQUENTIAL_KEY = OFF) ON [PRIMARY]
GO
/****** Object:  Index [IX_branch_setting_values_branch_id_setting_definition_id]    Script Date: 21/11/2026 01:38:05 م ******/
CREATE UNIQUE NONCLUSTERED INDEX [IX_branch_setting_values_branch_id_setting_definition_id] ON [dbo].[branch_setting_values]
(
	[branch_id] ASC,
	[setting_definition_id] ASC
)WITH (PAD_INDEX = OFF, STATISTICS_NORECOMPUTE = OFF, SORT_IN_TEMPDB = OFF, IGNORE_DUP_KEY = OFF, DROP_EXISTING = OFF, ONLINE = OFF, ALLOW_ROW_LOCKS = ON, ALLOW_PAGE_LOCKS = ON, OPTIMIZE_FOR_SEQUENTIAL_KEY = OFF) ON [PRIMARY]
GO
/****** Object:  Index [IX_branch_setting_values_setting_definition_id]    Script Date: 21/11/2026 01:38:05 م ******/
CREATE NONCLUSTERED INDEX [IX_branch_setting_values_setting_definition_id] ON [dbo].[branch_setting_values]
(
	[setting_definition_id] ASC
)WITH (PAD_INDEX = OFF, STATISTICS_NORECOMPUTE = OFF, SORT_IN_TEMPDB = OFF, DROP_EXISTING = OFF, ONLINE = OFF, ALLOW_ROW_LOCKS = ON, ALLOW_PAGE_LOCKS = ON, OPTIMIZE_FOR_SEQUENTIAL_KEY = OFF) ON [PRIMARY]
GO
/****** Object:  Index [IX_branch_settings_branch_id]    Script Date: 21/11/2026 01:38:05 م ******/
CREATE UNIQUE NONCLUSTERED INDEX [IX_branch_settings_branch_id] ON [dbo].[branch_settings]
(
	[branch_id] ASC
)WITH (PAD_INDEX = OFF, STATISTICS_NORECOMPUTE = OFF, SORT_IN_TEMPDB = OFF, IGNORE_DUP_KEY = OFF, DROP_EXISTING = OFF, ONLINE = OFF, ALLOW_ROW_LOCKS = ON, ALLOW_PAGE_LOCKS = ON, OPTIMIZE_FOR_SEQUENTIAL_KEY = OFF) ON [PRIMARY]
GO
/****** Object:  Index [IX_branch_stock_balances_branch_id_salon_id]    Script Date: 21/11/2026 01:38:05 م ******/
CREATE NONCLUSTERED INDEX [IX_branch_stock_balances_branch_id_salon_id] ON [dbo].[branch_stock_balances]
(
	[branch_id] ASC,
	[salon_id] ASC
)WITH (PAD_INDEX = OFF, STATISTICS_NORECOMPUTE = OFF, SORT_IN_TEMPDB = OFF, DROP_EXISTING = OFF, ONLINE = OFF, ALLOW_ROW_LOCKS = ON, ALLOW_PAGE_LOCKS = ON, OPTIMIZE_FOR_SEQUENTIAL_KEY = OFF) ON [PRIMARY]
GO
/****** Object:  Index [IX_branch_stock_balances_product_id_salon_id]    Script Date: 21/11/2026 01:38:05 م ******/
CREATE NONCLUSTERED INDEX [IX_branch_stock_balances_product_id_salon_id] ON [dbo].[branch_stock_balances]
(
	[product_id] ASC,
	[salon_id] ASC
)WITH (PAD_INDEX = OFF, STATISTICS_NORECOMPUTE = OFF, SORT_IN_TEMPDB = OFF, DROP_EXISTING = OFF, ONLINE = OFF, ALLOW_ROW_LOCKS = ON, ALLOW_PAGE_LOCKS = ON, OPTIMIZE_FOR_SEQUENTIAL_KEY = OFF) ON [PRIMARY]
GO
/****** Object:  Index [IX_branch_stock_balances_salon_id_branch_id_product_id]    Script Date: 21/11/2026 01:38:05 م ******/
CREATE UNIQUE NONCLUSTERED INDEX [IX_branch_stock_balances_salon_id_branch_id_product_id] ON [dbo].[branch_stock_balances]
(
	[salon_id] ASC,
	[branch_id] ASC,
	[product_id] ASC
)WITH (PAD_INDEX = OFF, STATISTICS_NORECOMPUTE = OFF, SORT_IN_TEMPDB = OFF, IGNORE_DUP_KEY = OFF, DROP_EXISTING = OFF, ONLINE = OFF, ALLOW_ROW_LOCKS = ON, ALLOW_PAGE_LOCKS = ON, OPTIMIZE_FOR_SEQUENTIAL_KEY = OFF) ON [PRIMARY]
GO
/****** Object:  Index [IX_branches_is_active_deleted_at_utc]    Script Date: 21/11/2026 01:38:05 م ******/
CREATE NONCLUSTERED INDEX [IX_branches_is_active_deleted_at_utc] ON [dbo].[branches]
(
	[is_active] ASC,
	[deleted_at_utc] ASC
)WITH (PAD_INDEX = OFF, STATISTICS_NORECOMPUTE = OFF, SORT_IN_TEMPDB = OFF, DROP_EXISTING = OFF, ONLINE = OFF, ALLOW_ROW_LOCKS = ON, ALLOW_PAGE_LOCKS = ON, OPTIMIZE_FOR_SEQUENTIAL_KEY = OFF) ON [PRIMARY]
GO
SET ANSI_PADDING ON
GO
/****** Object:  Index [IX_branches_salon_id_code]    Script Date: 21/11/2026 01:38:05 م ******/
CREATE UNIQUE NONCLUSTERED INDEX [IX_branches_salon_id_code] ON [dbo].[branches]
(
	[salon_id] ASC,
	[code] ASC
)WITH (PAD_INDEX = OFF, STATISTICS_NORECOMPUTE = OFF, SORT_IN_TEMPDB = OFF, IGNORE_DUP_KEY = OFF, DROP_EXISTING = OFF, ONLINE = OFF, ALLOW_ROW_LOCKS = ON, ALLOW_PAGE_LOCKS = ON, OPTIMIZE_FOR_SEQUENTIAL_KEY = OFF) ON [PRIMARY]
GO
SET ANSI_PADDING ON
GO
/****** Object:  Index [IX_branches_salon_id_name]    Script Date: 21/11/2026 01:38:05 م ******/
CREATE UNIQUE NONCLUSTERED INDEX [IX_branches_salon_id_name] ON [dbo].[branches]
(
	[salon_id] ASC,
	[name] ASC
)
WHERE ([deleted_at_utc] IS NULL)
WITH (PAD_INDEX = OFF, STATISTICS_NORECOMPUTE = OFF, SORT_IN_TEMPDB = OFF, IGNORE_DUP_KEY = OFF, DROP_EXISTING = OFF, ONLINE = OFF, ALLOW_ROW_LOCKS = ON, ALLOW_PAGE_LOCKS = ON, OPTIMIZE_FOR_SEQUENTIAL_KEY = OFF) ON [PRIMARY]
GO
SET ANSI_PADDING ON
GO
/****** Object:  Index [IX_cash_register_sessions_salon_id_branch_id_cashier_user_id_status]    Script Date: 21/11/2026 01:38:05 م ******/
CREATE UNIQUE NONCLUSTERED INDEX [IX_cash_register_sessions_salon_id_branch_id_cashier_user_id_status] ON [dbo].[cash_register_sessions]
(
	[salon_id] ASC,
	[branch_id] ASC,
	[cashier_user_id] ASC,
	[status] ASC
)
WHERE ([status]='OPEN')
WITH (PAD_INDEX = OFF, STATISTICS_NORECOMPUTE = OFF, SORT_IN_TEMPDB = OFF, IGNORE_DUP_KEY = OFF, DROP_EXISTING = OFF, ONLINE = OFF, ALLOW_ROW_LOCKS = ON, ALLOW_PAGE_LOCKS = ON, OPTIMIZE_FOR_SEQUENTIAL_KEY = OFF) ON [PRIMARY]
GO
/****** Object:  Index [IX_cash_register_sessions_salon_id_branch_id_opened_at_utc]    Script Date: 21/11/2026 01:38:05 م ******/
CREATE NONCLUSTERED INDEX [IX_cash_register_sessions_salon_id_branch_id_opened_at_utc] ON [dbo].[cash_register_sessions]
(
	[salon_id] ASC,
	[branch_id] ASC,
	[opened_at_utc] ASC
)WITH (PAD_INDEX = OFF, STATISTICS_NORECOMPUTE = OFF, SORT_IN_TEMPDB = OFF, DROP_EXISTING = OFF, ONLINE = OFF, ALLOW_ROW_LOCKS = ON, ALLOW_PAGE_LOCKS = ON, OPTIMIZE_FOR_SEQUENTIAL_KEY = OFF) ON [PRIMARY]
GO
/****** Object:  Index [IX_commission_rules_branch_id_salon_id]    Script Date: 21/11/2026 01:38:05 م ******/
CREATE NONCLUSTERED INDEX [IX_commission_rules_branch_id_salon_id] ON [dbo].[commission_rules]
(
	[branch_id] ASC,
	[salon_id] ASC
)WITH (PAD_INDEX = OFF, STATISTICS_NORECOMPUTE = OFF, SORT_IN_TEMPDB = OFF, DROP_EXISTING = OFF, ONLINE = OFF, ALLOW_ROW_LOCKS = ON, ALLOW_PAGE_LOCKS = ON, OPTIMIZE_FOR_SEQUENTIAL_KEY = OFF) ON [PRIMARY]
GO
/****** Object:  Index [IX_commission_rules_employee_id_salon_id]    Script Date: 21/11/2026 01:38:05 م ******/
CREATE NONCLUSTERED INDEX [IX_commission_rules_employee_id_salon_id] ON [dbo].[commission_rules]
(
	[employee_id] ASC,
	[salon_id] ASC
)WITH (PAD_INDEX = OFF, STATISTICS_NORECOMPUTE = OFF, SORT_IN_TEMPDB = OFF, DROP_EXISTING = OFF, ONLINE = OFF, ALLOW_ROW_LOCKS = ON, ALLOW_PAGE_LOCKS = ON, OPTIMIZE_FOR_SEQUENTIAL_KEY = OFF) ON [PRIMARY]
GO
/****** Object:  Index [IX_commission_rules_is_active_deleted_at_utc]    Script Date: 21/11/2026 01:38:05 م ******/
CREATE NONCLUSTERED INDEX [IX_commission_rules_is_active_deleted_at_utc] ON [dbo].[commission_rules]
(
	[is_active] ASC,
	[deleted_at_utc] ASC
)WITH (PAD_INDEX = OFF, STATISTICS_NORECOMPUTE = OFF, SORT_IN_TEMPDB = OFF, DROP_EXISTING = OFF, ONLINE = OFF, ALLOW_ROW_LOCKS = ON, ALLOW_PAGE_LOCKS = ON, OPTIMIZE_FOR_SEQUENTIAL_KEY = OFF) ON [PRIMARY]
GO
/****** Object:  Index [IX_commission_rules_product_id_salon_id]    Script Date: 21/11/2026 01:38:05 م ******/
CREATE NONCLUSTERED INDEX [IX_commission_rules_product_id_salon_id] ON [dbo].[commission_rules]
(
	[product_id] ASC,
	[salon_id] ASC
)WITH (PAD_INDEX = OFF, STATISTICS_NORECOMPUTE = OFF, SORT_IN_TEMPDB = OFF, DROP_EXISTING = OFF, ONLINE = OFF, ALLOW_ROW_LOCKS = ON, ALLOW_PAGE_LOCKS = ON, OPTIMIZE_FOR_SEQUENTIAL_KEY = OFF) ON [PRIMARY]
GO
SET ANSI_PADDING ON
GO
/****** Object:  Index [IX_commission_rules_salon_id_branch_id_employee_id_applies_to_effective_from]    Script Date: 21/11/2026 01:38:05 م ******/
CREATE NONCLUSTERED INDEX [IX_commission_rules_salon_id_branch_id_employee_id_applies_to_effective_from] ON [dbo].[commission_rules]
(
	[salon_id] ASC,
	[branch_id] ASC,
	[employee_id] ASC,
	[applies_to] ASC,
	[effective_from] ASC
)WITH (PAD_INDEX = OFF, STATISTICS_NORECOMPUTE = OFF, SORT_IN_TEMPDB = OFF, DROP_EXISTING = OFF, ONLINE = OFF, ALLOW_ROW_LOCKS = ON, ALLOW_PAGE_LOCKS = ON, OPTIMIZE_FOR_SEQUENTIAL_KEY = OFF) ON [PRIMARY]
GO
SET ANSI_PADDING ON
GO
/****** Object:  Index [IX_commission_rules_salon_id_code]    Script Date: 21/11/2026 01:38:05 م ******/
CREATE UNIQUE NONCLUSTERED INDEX [IX_commission_rules_salon_id_code] ON [dbo].[commission_rules]
(
	[salon_id] ASC,
	[code] ASC
)
WHERE ([deleted_at_utc] IS NULL)
WITH (PAD_INDEX = OFF, STATISTICS_NORECOMPUTE = OFF, SORT_IN_TEMPDB = OFF, IGNORE_DUP_KEY = OFF, DROP_EXISTING = OFF, ONLINE = OFF, ALLOW_ROW_LOCKS = ON, ALLOW_PAGE_LOCKS = ON, OPTIMIZE_FOR_SEQUENTIAL_KEY = OFF) ON [PRIMARY]
GO
/****** Object:  Index [IX_commission_rules_service_id_salon_id]    Script Date: 21/11/2026 01:38:05 م ******/
CREATE NONCLUSTERED INDEX [IX_commission_rules_service_id_salon_id] ON [dbo].[commission_rules]
(
	[service_id] ASC,
	[salon_id] ASC
)WITH (PAD_INDEX = OFF, STATISTICS_NORECOMPUTE = OFF, SORT_IN_TEMPDB = OFF, DROP_EXISTING = OFF, ONLINE = OFF, ALLOW_ROW_LOCKS = ON, ALLOW_PAGE_LOCKS = ON, OPTIMIZE_FOR_SEQUENTIAL_KEY = OFF) ON [PRIMARY]
GO
SET ANSI_PADDING ON
GO
/****** Object:  Index [IX_country_profiles_country_code]    Script Date: 21/11/2026 01:38:05 م ******/
CREATE UNIQUE NONCLUSTERED INDEX [IX_country_profiles_country_code] ON [dbo].[country_profiles]
(
	[country_code] ASC
)WITH (PAD_INDEX = OFF, STATISTICS_NORECOMPUTE = OFF, SORT_IN_TEMPDB = OFF, IGNORE_DUP_KEY = OFF, DROP_EXISTING = OFF, ONLINE = OFF, ALLOW_ROW_LOCKS = ON, ALLOW_PAGE_LOCKS = ON, OPTIMIZE_FOR_SEQUENTIAL_KEY = OFF) ON [PRIMARY]
GO
/****** Object:  Index [IX_country_profiles_is_active_deleted_at_utc]    Script Date: 21/11/2026 01:38:05 م ******/
CREATE NONCLUSTERED INDEX [IX_country_profiles_is_active_deleted_at_utc] ON [dbo].[country_profiles]
(
	[is_active] ASC,
	[deleted_at_utc] ASC
)WITH (PAD_INDEX = OFF, STATISTICS_NORECOMPUTE = OFF, SORT_IN_TEMPDB = OFF, DROP_EXISTING = OFF, ONLINE = OFF, ALLOW_ROW_LOCKS = ON, ALLOW_PAGE_LOCKS = ON, OPTIMIZE_FOR_SEQUENTIAL_KEY = OFF) ON [PRIMARY]
GO
/****** Object:  Index [IX_customer_activations_customer_id_redeemed_at_utc_revoked_at_utc]    Script Date: 21/11/2026 01:38:05 م ******/
CREATE NONCLUSTERED INDEX [IX_customer_activations_customer_id_redeemed_at_utc_revoked_at_utc] ON [dbo].[customer_activations]
(
	[customer_id] ASC,
	[redeemed_at_utc] ASC,
	[revoked_at_utc] ASC
)WITH (PAD_INDEX = OFF, STATISTICS_NORECOMPUTE = OFF, SORT_IN_TEMPDB = OFF, DROP_EXISTING = OFF, ONLINE = OFF, ALLOW_ROW_LOCKS = ON, ALLOW_PAGE_LOCKS = ON, OPTIMIZE_FOR_SEQUENTIAL_KEY = OFF) ON [PRIMARY]
GO
/****** Object:  Index [IX_customer_activations_customer_id_salon_id]    Script Date: 21/11/2026 01:38:05 م ******/
CREATE NONCLUSTERED INDEX [IX_customer_activations_customer_id_salon_id] ON [dbo].[customer_activations]
(
	[customer_id] ASC,
	[salon_id] ASC
)WITH (PAD_INDEX = OFF, STATISTICS_NORECOMPUTE = OFF, SORT_IN_TEMPDB = OFF, DROP_EXISTING = OFF, ONLINE = OFF, ALLOW_ROW_LOCKS = ON, ALLOW_PAGE_LOCKS = ON, OPTIMIZE_FOR_SEQUENTIAL_KEY = OFF) ON [PRIMARY]
GO
/****** Object:  Index [IX_customer_activations_default_branch_id_salon_id]    Script Date: 21/11/2026 01:38:05 م ******/
CREATE NONCLUSTERED INDEX [IX_customer_activations_default_branch_id_salon_id] ON [dbo].[customer_activations]
(
	[default_branch_id] ASC,
	[salon_id] ASC
)WITH (PAD_INDEX = OFF, STATISTICS_NORECOMPUTE = OFF, SORT_IN_TEMPDB = OFF, DROP_EXISTING = OFF, ONLINE = OFF, ALLOW_ROW_LOCKS = ON, ALLOW_PAGE_LOCKS = ON, OPTIMIZE_FOR_SEQUENTIAL_KEY = OFF) ON [PRIMARY]
GO
SET ANSI_PADDING ON
GO
/****** Object:  Index [IX_customer_activations_token_hash]    Script Date: 21/11/2026 01:38:05 م ******/
CREATE UNIQUE NONCLUSTERED INDEX [IX_customer_activations_token_hash] ON [dbo].[customer_activations]
(
	[token_hash] ASC
)WITH (PAD_INDEX = OFF, STATISTICS_NORECOMPUTE = OFF, SORT_IN_TEMPDB = OFF, IGNORE_DUP_KEY = OFF, DROP_EXISTING = OFF, ONLINE = OFF, ALLOW_ROW_LOCKS = ON, ALLOW_PAGE_LOCKS = ON, OPTIMIZE_FOR_SEQUENTIAL_KEY = OFF) ON [PRIMARY]
GO
/****** Object:  Index [IX_customer_appointment_reviews_appointment_id]    Script Date: 21/11/2026 01:38:05 م ******/
CREATE NONCLUSTERED INDEX [IX_customer_appointment_reviews_appointment_id] ON [dbo].[customer_appointment_reviews]
(
	[appointment_id] ASC
)WITH (PAD_INDEX = OFF, STATISTICS_NORECOMPUTE = OFF, SORT_IN_TEMPDB = OFF, DROP_EXISTING = OFF, ONLINE = OFF, ALLOW_ROW_LOCKS = ON, ALLOW_PAGE_LOCKS = ON, OPTIMIZE_FOR_SEQUENTIAL_KEY = OFF) ON [PRIMARY]
GO
/****** Object:  Index [IX_customer_appointment_reviews_customer_id_salon_id]    Script Date: 21/11/2026 01:38:05 م ******/
CREATE NONCLUSTERED INDEX [IX_customer_appointment_reviews_customer_id_salon_id] ON [dbo].[customer_appointment_reviews]
(
	[customer_id] ASC,
	[salon_id] ASC
)WITH (PAD_INDEX = OFF, STATISTICS_NORECOMPUTE = OFF, SORT_IN_TEMPDB = OFF, DROP_EXISTING = OFF, ONLINE = OFF, ALLOW_ROW_LOCKS = ON, ALLOW_PAGE_LOCKS = ON, OPTIMIZE_FOR_SEQUENTIAL_KEY = OFF) ON [PRIMARY]
GO
/****** Object:  Index [IX_customer_appointment_reviews_salon_id_customer_id_appointment_id]    Script Date: 21/11/2026 01:38:05 م ******/
CREATE UNIQUE NONCLUSTERED INDEX [IX_customer_appointment_reviews_salon_id_customer_id_appointment_id] ON [dbo].[customer_appointment_reviews]
(
	[salon_id] ASC,
	[customer_id] ASC,
	[appointment_id] ASC
)WITH (PAD_INDEX = OFF, STATISTICS_NORECOMPUTE = OFF, SORT_IN_TEMPDB = OFF, IGNORE_DUP_KEY = OFF, DROP_EXISTING = OFF, ONLINE = OFF, ALLOW_ROW_LOCKS = ON, ALLOW_PAGE_LOCKS = ON, OPTIMIZE_FOR_SEQUENTIAL_KEY = OFF) ON [PRIMARY]
GO
/****** Object:  Index [IX_customer_device_registrations_customer_id_salon_id]    Script Date: 21/11/2026 01:38:05 م ******/
CREATE NONCLUSTERED INDEX [IX_customer_device_registrations_customer_id_salon_id] ON [dbo].[customer_device_registrations]
(
	[customer_id] ASC,
	[salon_id] ASC
)WITH (PAD_INDEX = OFF, STATISTICS_NORECOMPUTE = OFF, SORT_IN_TEMPDB = OFF, DROP_EXISTING = OFF, ONLINE = OFF, ALLOW_ROW_LOCKS = ON, ALLOW_PAGE_LOCKS = ON, OPTIMIZE_FOR_SEQUENTIAL_KEY = OFF) ON [PRIMARY]
GO
/****** Object:  Index [IX_customer_device_registrations_is_active_deleted_at_utc]    Script Date: 21/11/2026 01:38:05 م ******/
CREATE NONCLUSTERED INDEX [IX_customer_device_registrations_is_active_deleted_at_utc] ON [dbo].[customer_device_registrations]
(
	[is_active] ASC,
	[deleted_at_utc] ASC
)WITH (PAD_INDEX = OFF, STATISTICS_NORECOMPUTE = OFF, SORT_IN_TEMPDB = OFF, DROP_EXISTING = OFF, ONLINE = OFF, ALLOW_ROW_LOCKS = ON, ALLOW_PAGE_LOCKS = ON, OPTIMIZE_FOR_SEQUENTIAL_KEY = OFF) ON [PRIMARY]
GO
SET ANSI_PADDING ON
GO
/****** Object:  Index [IX_customer_device_registrations_salon_id_customer_id_installation_id]    Script Date: 21/11/2026 01:38:05 م ******/
CREATE UNIQUE NONCLUSTERED INDEX [IX_customer_device_registrations_salon_id_customer_id_installation_id] ON [dbo].[customer_device_registrations]
(
	[salon_id] ASC,
	[customer_id] ASC,
	[installation_id] ASC
)WITH (PAD_INDEX = OFF, STATISTICS_NORECOMPUTE = OFF, SORT_IN_TEMPDB = OFF, IGNORE_DUP_KEY = OFF, DROP_EXISTING = OFF, ONLINE = OFF, ALLOW_ROW_LOCKS = ON, ALLOW_PAGE_LOCKS = ON, OPTIMIZE_FOR_SEQUENTIAL_KEY = OFF) ON [PRIMARY]
GO
SET ANSI_PADDING ON
GO
/****** Object:  Index [IX_customer_device_registrations_salon_id_push_token]    Script Date: 21/11/2026 01:38:05 م ******/
CREATE NONCLUSTERED INDEX [IX_customer_device_registrations_salon_id_push_token] ON [dbo].[customer_device_registrations]
(
	[salon_id] ASC,
	[push_token] ASC
)WITH (PAD_INDEX = OFF, STATISTICS_NORECOMPUTE = OFF, SORT_IN_TEMPDB = OFF, DROP_EXISTING = OFF, ONLINE = OFF, ALLOW_ROW_LOCKS = ON, ALLOW_PAGE_LOCKS = ON, OPTIMIZE_FOR_SEQUENTIAL_KEY = OFF) ON [PRIMARY]
GO
/****** Object:  Index [IX_customer_favourites_customer_id_salon_id]    Script Date: 21/11/2026 01:38:05 م ******/
CREATE NONCLUSTERED INDEX [IX_customer_favourites_customer_id_salon_id] ON [dbo].[customer_favourites]
(
	[customer_id] ASC,
	[salon_id] ASC
)WITH (PAD_INDEX = OFF, STATISTICS_NORECOMPUTE = OFF, SORT_IN_TEMPDB = OFF, DROP_EXISTING = OFF, ONLINE = OFF, ALLOW_ROW_LOCKS = ON, ALLOW_PAGE_LOCKS = ON, OPTIMIZE_FOR_SEQUENTIAL_KEY = OFF) ON [PRIMARY]
GO
SET ANSI_PADDING ON
GO
/****** Object:  Index [IX_customer_favourites_salon_id_customer_id_target_type_target_id]    Script Date: 21/11/2026 01:38:05 م ******/
CREATE UNIQUE NONCLUSTERED INDEX [IX_customer_favourites_salon_id_customer_id_target_type_target_id] ON [dbo].[customer_favourites]
(
	[salon_id] ASC,
	[customer_id] ASC,
	[target_type] ASC,
	[target_id] ASC
)WITH (PAD_INDEX = OFF, STATISTICS_NORECOMPUTE = OFF, SORT_IN_TEMPDB = OFF, IGNORE_DUP_KEY = OFF, DROP_EXISTING = OFF, ONLINE = OFF, ALLOW_ROW_LOCKS = ON, ALLOW_PAGE_LOCKS = ON, OPTIMIZE_FOR_SEQUENTIAL_KEY = OFF) ON [PRIMARY]
GO
/****** Object:  Index [IX_customer_notifications_customer_id_salon_id]    Script Date: 21/11/2026 01:38:05 م ******/
CREATE NONCLUSTERED INDEX [IX_customer_notifications_customer_id_salon_id] ON [dbo].[customer_notifications]
(
	[customer_id] ASC,
	[salon_id] ASC
)WITH (PAD_INDEX = OFF, STATISTICS_NORECOMPUTE = OFF, SORT_IN_TEMPDB = OFF, DROP_EXISTING = OFF, ONLINE = OFF, ALLOW_ROW_LOCKS = ON, ALLOW_PAGE_LOCKS = ON, OPTIMIZE_FOR_SEQUENTIAL_KEY = OFF) ON [PRIMARY]
GO
/****** Object:  Index [IX_customer_notifications_salon_id_customer_id_occurred_at_utc]    Script Date: 21/11/2026 01:38:05 م ******/
CREATE NONCLUSTERED INDEX [IX_customer_notifications_salon_id_customer_id_occurred_at_utc] ON [dbo].[customer_notifications]
(
	[salon_id] ASC,
	[customer_id] ASC,
	[occurred_at_utc] ASC
)WITH (PAD_INDEX = OFF, STATISTICS_NORECOMPUTE = OFF, SORT_IN_TEMPDB = OFF, DROP_EXISTING = OFF, ONLINE = OFF, ALLOW_ROW_LOCKS = ON, ALLOW_PAGE_LOCKS = ON, OPTIMIZE_FOR_SEQUENTIAL_KEY = OFF) ON [PRIMARY]
GO
/****** Object:  Index [IX_customer_notifications_salon_id_customer_id_read_at_utc]    Script Date: 21/11/2026 01:38:05 م ******/
CREATE NONCLUSTERED INDEX [IX_customer_notifications_salon_id_customer_id_read_at_utc] ON [dbo].[customer_notifications]
(
	[salon_id] ASC,
	[customer_id] ASC,
	[read_at_utc] ASC
)WITH (PAD_INDEX = OFF, STATISTICS_NORECOMPUTE = OFF, SORT_IN_TEMPDB = OFF, DROP_EXISTING = OFF, ONLINE = OFF, ALLOW_ROW_LOCKS = ON, ALLOW_PAGE_LOCKS = ON, OPTIMIZE_FOR_SEQUENTIAL_KEY = OFF) ON [PRIMARY]
GO
/****** Object:  Index [IX_customer_offer_branches_branch_id]    Script Date: 21/11/2026 01:38:05 م ******/
CREATE NONCLUSTERED INDEX [IX_customer_offer_branches_branch_id] ON [dbo].[customer_offer_branches]
(
	[branch_id] ASC
)WITH (PAD_INDEX = OFF, STATISTICS_NORECOMPUTE = OFF, SORT_IN_TEMPDB = OFF, DROP_EXISTING = OFF, ONLINE = OFF, ALLOW_ROW_LOCKS = ON, ALLOW_PAGE_LOCKS = ON, OPTIMIZE_FOR_SEQUENTIAL_KEY = OFF) ON [PRIMARY]
GO
/****** Object:  Index [IX_customer_offer_branches_offer_id_branch_id]    Script Date: 21/11/2026 01:38:05 م ******/
CREATE UNIQUE NONCLUSTERED INDEX [IX_customer_offer_branches_offer_id_branch_id] ON [dbo].[customer_offer_branches]
(
	[offer_id] ASC,
	[branch_id] ASC
)WITH (PAD_INDEX = OFF, STATISTICS_NORECOMPUTE = OFF, SORT_IN_TEMPDB = OFF, IGNORE_DUP_KEY = OFF, DROP_EXISTING = OFF, ONLINE = OFF, ALLOW_ROW_LOCKS = ON, ALLOW_PAGE_LOCKS = ON, OPTIMIZE_FOR_SEQUENTIAL_KEY = OFF) ON [PRIMARY]
GO
/****** Object:  Index [IX_customer_offer_redemptions_branch_id]    Script Date: 21/11/2026 01:38:05 م ******/
CREATE NONCLUSTERED INDEX [IX_customer_offer_redemptions_branch_id] ON [dbo].[customer_offer_redemptions]
(
	[branch_id] ASC
)WITH (PAD_INDEX = OFF, STATISTICS_NORECOMPUTE = OFF, SORT_IN_TEMPDB = OFF, DROP_EXISTING = OFF, ONLINE = OFF, ALLOW_ROW_LOCKS = ON, ALLOW_PAGE_LOCKS = ON, OPTIMIZE_FOR_SEQUENTIAL_KEY = OFF) ON [PRIMARY]
GO
/****** Object:  Index [IX_customer_offer_redemptions_customer_id]    Script Date: 21/11/2026 01:38:05 م ******/
CREATE NONCLUSTERED INDEX [IX_customer_offer_redemptions_customer_id] ON [dbo].[customer_offer_redemptions]
(
	[customer_id] ASC
)WITH (PAD_INDEX = OFF, STATISTICS_NORECOMPUTE = OFF, SORT_IN_TEMPDB = OFF, DROP_EXISTING = OFF, ONLINE = OFF, ALLOW_ROW_LOCKS = ON, ALLOW_PAGE_LOCKS = ON, OPTIMIZE_FOR_SEQUENTIAL_KEY = OFF) ON [PRIMARY]
GO
/****** Object:  Index [IX_customer_offer_redemptions_invoice_id]    Script Date: 21/11/2026 01:38:05 م ******/
CREATE UNIQUE NONCLUSTERED INDEX [IX_customer_offer_redemptions_invoice_id] ON [dbo].[customer_offer_redemptions]
(
	[invoice_id] ASC
)
WHERE ([invoice_id] IS NOT NULL)
WITH (PAD_INDEX = OFF, STATISTICS_NORECOMPUTE = OFF, SORT_IN_TEMPDB = OFF, IGNORE_DUP_KEY = OFF, DROP_EXISTING = OFF, ONLINE = OFF, ALLOW_ROW_LOCKS = ON, ALLOW_PAGE_LOCKS = ON, OPTIMIZE_FOR_SEQUENTIAL_KEY = OFF) ON [PRIMARY]
GO
/****** Object:  Index [IX_customer_offer_redemptions_offer_id]    Script Date: 21/11/2026 01:38:05 م ******/
CREATE NONCLUSTERED INDEX [IX_customer_offer_redemptions_offer_id] ON [dbo].[customer_offer_redemptions]
(
	[offer_id] ASC
)WITH (PAD_INDEX = OFF, STATISTICS_NORECOMPUTE = OFF, SORT_IN_TEMPDB = OFF, DROP_EXISTING = OFF, ONLINE = OFF, ALLOW_ROW_LOCKS = ON, ALLOW_PAGE_LOCKS = ON, OPTIMIZE_FOR_SEQUENTIAL_KEY = OFF) ON [PRIMARY]
GO
/****** Object:  Index [IX_customer_offer_redemptions_salon_id_customer_id_offer_id_redeemed_at_utc]    Script Date: 21/11/2026 01:38:05 م ******/
CREATE NONCLUSTERED INDEX [IX_customer_offer_redemptions_salon_id_customer_id_offer_id_redeemed_at_utc] ON [dbo].[customer_offer_redemptions]
(
	[salon_id] ASC,
	[customer_id] ASC,
	[offer_id] ASC,
	[redeemed_at_utc] ASC
)WITH (PAD_INDEX = OFF, STATISTICS_NORECOMPUTE = OFF, SORT_IN_TEMPDB = OFF, DROP_EXISTING = OFF, ONLINE = OFF, ALLOW_ROW_LOCKS = ON, ALLOW_PAGE_LOCKS = ON, OPTIMIZE_FOR_SEQUENTIAL_KEY = OFF) ON [PRIMARY]
GO
/****** Object:  Index [IX_customer_offer_services_offer_id_service_id]    Script Date: 21/11/2026 01:38:05 م ******/
CREATE UNIQUE NONCLUSTERED INDEX [IX_customer_offer_services_offer_id_service_id] ON [dbo].[customer_offer_services]
(
	[offer_id] ASC,
	[service_id] ASC
)WITH (PAD_INDEX = OFF, STATISTICS_NORECOMPUTE = OFF, SORT_IN_TEMPDB = OFF, IGNORE_DUP_KEY = OFF, DROP_EXISTING = OFF, ONLINE = OFF, ALLOW_ROW_LOCKS = ON, ALLOW_PAGE_LOCKS = ON, OPTIMIZE_FOR_SEQUENTIAL_KEY = OFF) ON [PRIMARY]
GO
/****** Object:  Index [IX_customer_offer_services_service_id]    Script Date: 21/11/2026 01:38:05 م ******/
CREATE NONCLUSTERED INDEX [IX_customer_offer_services_service_id] ON [dbo].[customer_offer_services]
(
	[service_id] ASC
)WITH (PAD_INDEX = OFF, STATISTICS_NORECOMPUTE = OFF, SORT_IN_TEMPDB = OFF, DROP_EXISTING = OFF, ONLINE = OFF, ALLOW_ROW_LOCKS = ON, ALLOW_PAGE_LOCKS = ON, OPTIMIZE_FOR_SEQUENTIAL_KEY = OFF) ON [PRIMARY]
GO
/****** Object:  Index [IX_customer_offers_is_active_deleted_at_utc]    Script Date: 21/11/2026 01:38:05 م ******/
CREATE NONCLUSTERED INDEX [IX_customer_offers_is_active_deleted_at_utc] ON [dbo].[customer_offers]
(
	[is_active] ASC,
	[deleted_at_utc] ASC
)WITH (PAD_INDEX = OFF, STATISTICS_NORECOMPUTE = OFF, SORT_IN_TEMPDB = OFF, DROP_EXISTING = OFF, ONLINE = OFF, ALLOW_ROW_LOCKS = ON, ALLOW_PAGE_LOCKS = ON, OPTIMIZE_FOR_SEQUENTIAL_KEY = OFF) ON [PRIMARY]
GO
SET ANSI_PADDING ON
GO
/****** Object:  Index [IX_customer_offers_salon_id_code]    Script Date: 21/11/2026 01:38:05 م ******/
CREATE UNIQUE NONCLUSTERED INDEX [IX_customer_offers_salon_id_code] ON [dbo].[customer_offers]
(
	[salon_id] ASC,
	[code] ASC
)WITH (PAD_INDEX = OFF, STATISTICS_NORECOMPUTE = OFF, SORT_IN_TEMPDB = OFF, IGNORE_DUP_KEY = OFF, DROP_EXISTING = OFF, ONLINE = OFF, ALLOW_ROW_LOCKS = ON, ALLOW_PAGE_LOCKS = ON, OPTIMIZE_FOR_SEQUENTIAL_KEY = OFF) ON [PRIMARY]
GO
/****** Object:  Index [IX_customer_package_balances_customer_package_id_salon_id]    Script Date: 21/11/2026 01:38:05 م ******/
CREATE NONCLUSTERED INDEX [IX_customer_package_balances_customer_package_id_salon_id] ON [dbo].[customer_package_balances]
(
	[customer_package_id] ASC,
	[salon_id] ASC
)WITH (PAD_INDEX = OFF, STATISTICS_NORECOMPUTE = OFF, SORT_IN_TEMPDB = OFF, DROP_EXISTING = OFF, ONLINE = OFF, ALLOW_ROW_LOCKS = ON, ALLOW_PAGE_LOCKS = ON, OPTIMIZE_FOR_SEQUENTIAL_KEY = OFF) ON [PRIMARY]
GO
/****** Object:  Index [IX_customer_package_balances_salon_id_customer_package_id_service_package_item_id]    Script Date: 21/11/2026 01:38:05 م ******/
CREATE UNIQUE NONCLUSTERED INDEX [IX_customer_package_balances_salon_id_customer_package_id_service_package_item_id] ON [dbo].[customer_package_balances]
(
	[salon_id] ASC,
	[customer_package_id] ASC,
	[service_package_item_id] ASC
)WITH (PAD_INDEX = OFF, STATISTICS_NORECOMPUTE = OFF, SORT_IN_TEMPDB = OFF, IGNORE_DUP_KEY = OFF, DROP_EXISTING = OFF, ONLINE = OFF, ALLOW_ROW_LOCKS = ON, ALLOW_PAGE_LOCKS = ON, OPTIMIZE_FOR_SEQUENTIAL_KEY = OFF) ON [PRIMARY]
GO
/****** Object:  Index [IX_customer_package_balances_salon_id_service_id_remaining_quantity]    Script Date: 21/11/2026 01:38:05 م ******/
CREATE NONCLUSTERED INDEX [IX_customer_package_balances_salon_id_service_id_remaining_quantity] ON [dbo].[customer_package_balances]
(
	[salon_id] ASC,
	[service_id] ASC,
	[remaining_quantity] ASC
)WITH (PAD_INDEX = OFF, STATISTICS_NORECOMPUTE = OFF, SORT_IN_TEMPDB = OFF, DROP_EXISTING = OFF, ONLINE = OFF, ALLOW_ROW_LOCKS = ON, ALLOW_PAGE_LOCKS = ON, OPTIMIZE_FOR_SEQUENTIAL_KEY = OFF) ON [PRIMARY]
GO
/****** Object:  Index [IX_customer_package_balances_service_id_salon_id]    Script Date: 21/11/2026 01:38:05 م ******/
CREATE NONCLUSTERED INDEX [IX_customer_package_balances_service_id_salon_id] ON [dbo].[customer_package_balances]
(
	[service_id] ASC,
	[salon_id] ASC
)WITH (PAD_INDEX = OFF, STATISTICS_NORECOMPUTE = OFF, SORT_IN_TEMPDB = OFF, DROP_EXISTING = OFF, ONLINE = OFF, ALLOW_ROW_LOCKS = ON, ALLOW_PAGE_LOCKS = ON, OPTIMIZE_FOR_SEQUENTIAL_KEY = OFF) ON [PRIMARY]
GO
/****** Object:  Index [IX_customer_package_balances_service_package_item_id_salon_id]    Script Date: 21/11/2026 01:38:05 م ******/
CREATE NONCLUSTERED INDEX [IX_customer_package_balances_service_package_item_id_salon_id] ON [dbo].[customer_package_balances]
(
	[service_package_item_id] ASC,
	[salon_id] ASC
)WITH (PAD_INDEX = OFF, STATISTICS_NORECOMPUTE = OFF, SORT_IN_TEMPDB = OFF, DROP_EXISTING = OFF, ONLINE = OFF, ALLOW_ROW_LOCKS = ON, ALLOW_PAGE_LOCKS = ON, OPTIMIZE_FOR_SEQUENTIAL_KEY = OFF) ON [PRIMARY]
GO
/****** Object:  Index [IX_customer_package_usage_transactions_branch_id_salon_id]    Script Date: 21/11/2026 01:38:05 م ******/
CREATE NONCLUSTERED INDEX [IX_customer_package_usage_transactions_branch_id_salon_id] ON [dbo].[customer_package_usage_transactions]
(
	[branch_id] ASC,
	[salon_id] ASC
)WITH (PAD_INDEX = OFF, STATISTICS_NORECOMPUTE = OFF, SORT_IN_TEMPDB = OFF, DROP_EXISTING = OFF, ONLINE = OFF, ALLOW_ROW_LOCKS = ON, ALLOW_PAGE_LOCKS = ON, OPTIMIZE_FOR_SEQUENTIAL_KEY = OFF) ON [PRIMARY]
GO
/****** Object:  Index [IX_customer_package_usage_transactions_customer_id_salon_id]    Script Date: 21/11/2026 01:38:05 م ******/
CREATE NONCLUSTERED INDEX [IX_customer_package_usage_transactions_customer_id_salon_id] ON [dbo].[customer_package_usage_transactions]
(
	[customer_id] ASC,
	[salon_id] ASC
)WITH (PAD_INDEX = OFF, STATISTICS_NORECOMPUTE = OFF, SORT_IN_TEMPDB = OFF, DROP_EXISTING = OFF, ONLINE = OFF, ALLOW_ROW_LOCKS = ON, ALLOW_PAGE_LOCKS = ON, OPTIMIZE_FOR_SEQUENTIAL_KEY = OFF) ON [PRIMARY]
GO
/****** Object:  Index [IX_customer_package_usage_transactions_customer_package_balance_id_salon_id_customer_package_id]    Script Date: 21/11/2026 01:38:05 م ******/
CREATE NONCLUSTERED INDEX [IX_customer_package_usage_transactions_customer_package_balance_id_salon_id_customer_package_id] ON [dbo].[customer_package_usage_transactions]
(
	[customer_package_balance_id] ASC,
	[salon_id] ASC,
	[customer_package_id] ASC
)WITH (PAD_INDEX = OFF, STATISTICS_NORECOMPUTE = OFF, SORT_IN_TEMPDB = OFF, DROP_EXISTING = OFF, ONLINE = OFF, ALLOW_ROW_LOCKS = ON, ALLOW_PAGE_LOCKS = ON, OPTIMIZE_FOR_SEQUENTIAL_KEY = OFF) ON [PRIMARY]
GO
/****** Object:  Index [IX_customer_package_usage_transactions_customer_package_id_salon_id]    Script Date: 21/11/2026 01:38:05 م ******/
CREATE NONCLUSTERED INDEX [IX_customer_package_usage_transactions_customer_package_id_salon_id] ON [dbo].[customer_package_usage_transactions]
(
	[customer_package_id] ASC,
	[salon_id] ASC
)WITH (PAD_INDEX = OFF, STATISTICS_NORECOMPUTE = OFF, SORT_IN_TEMPDB = OFF, DROP_EXISTING = OFF, ONLINE = OFF, ALLOW_ROW_LOCKS = ON, ALLOW_PAGE_LOCKS = ON, OPTIMIZE_FOR_SEQUENTIAL_KEY = OFF) ON [PRIMARY]
GO
/****** Object:  Index [IX_customer_package_usage_transactions_invoice_id_salon_id_branch_id]    Script Date: 21/11/2026 01:38:05 م ******/
CREATE NONCLUSTERED INDEX [IX_customer_package_usage_transactions_invoice_id_salon_id_branch_id] ON [dbo].[customer_package_usage_transactions]
(
	[invoice_id] ASC,
	[salon_id] ASC,
	[branch_id] ASC
)WITH (PAD_INDEX = OFF, STATISTICS_NORECOMPUTE = OFF, SORT_IN_TEMPDB = OFF, DROP_EXISTING = OFF, ONLINE = OFF, ALLOW_ROW_LOCKS = ON, ALLOW_PAGE_LOCKS = ON, OPTIMIZE_FOR_SEQUENTIAL_KEY = OFF) ON [PRIMARY]
GO
/****** Object:  Index [IX_customer_package_usage_transactions_invoice_line_id_salon_id_invoice_id]    Script Date: 21/11/2026 01:38:05 م ******/
CREATE NONCLUSTERED INDEX [IX_customer_package_usage_transactions_invoice_line_id_salon_id_invoice_id] ON [dbo].[customer_package_usage_transactions]
(
	[invoice_line_id] ASC,
	[salon_id] ASC,
	[invoice_id] ASC
)WITH (PAD_INDEX = OFF, STATISTICS_NORECOMPUTE = OFF, SORT_IN_TEMPDB = OFF, DROP_EXISTING = OFF, ONLINE = OFF, ALLOW_ROW_LOCKS = ON, ALLOW_PAGE_LOCKS = ON, OPTIMIZE_FOR_SEQUENTIAL_KEY = OFF) ON [PRIMARY]
GO
/****** Object:  Index [IX_customer_package_usage_transactions_reverses_transaction_id_salon_id_customer_package_id]    Script Date: 21/11/2026 01:38:05 م ******/
CREATE NONCLUSTERED INDEX [IX_customer_package_usage_transactions_reverses_transaction_id_salon_id_customer_package_id] ON [dbo].[customer_package_usage_transactions]
(
	[reverses_transaction_id] ASC,
	[salon_id] ASC,
	[customer_package_id] ASC
)WITH (PAD_INDEX = OFF, STATISTICS_NORECOMPUTE = OFF, SORT_IN_TEMPDB = OFF, DROP_EXISTING = OFF, ONLINE = OFF, ALLOW_ROW_LOCKS = ON, ALLOW_PAGE_LOCKS = ON, OPTIMIZE_FOR_SEQUENTIAL_KEY = OFF) ON [PRIMARY]
GO
/****** Object:  Index [IX_customer_package_usage_transactions_sales_return_id_salon_id_branch_id_invoice_id]    Script Date: 21/11/2026 01:38:05 م ******/
CREATE NONCLUSTERED INDEX [IX_customer_package_usage_transactions_sales_return_id_salon_id_branch_id_invoice_id] ON [dbo].[customer_package_usage_transactions]
(
	[sales_return_id] ASC,
	[salon_id] ASC,
	[branch_id] ASC,
	[invoice_id] ASC
)WITH (PAD_INDEX = OFF, STATISTICS_NORECOMPUTE = OFF, SORT_IN_TEMPDB = OFF, DROP_EXISTING = OFF, ONLINE = OFF, ALLOW_ROW_LOCKS = ON, ALLOW_PAGE_LOCKS = ON, OPTIMIZE_FOR_SEQUENTIAL_KEY = OFF) ON [PRIMARY]
GO
/****** Object:  Index [IX_customer_package_usage_transactions_salon_id_branch_id_occurred_at_utc]    Script Date: 21/11/2026 01:38:05 م ******/
CREATE NONCLUSTERED INDEX [IX_customer_package_usage_transactions_salon_id_branch_id_occurred_at_utc] ON [dbo].[customer_package_usage_transactions]
(
	[salon_id] ASC,
	[branch_id] ASC,
	[occurred_at_utc] ASC
)WITH (PAD_INDEX = OFF, STATISTICS_NORECOMPUTE = OFF, SORT_IN_TEMPDB = OFF, DROP_EXISTING = OFF, ONLINE = OFF, ALLOW_ROW_LOCKS = ON, ALLOW_PAGE_LOCKS = ON, OPTIMIZE_FOR_SEQUENTIAL_KEY = OFF) ON [PRIMARY]
GO
/****** Object:  Index [IX_customer_package_usage_transactions_salon_id_customer_id_occurred_at_utc]    Script Date: 21/11/2026 01:38:05 م ******/
CREATE NONCLUSTERED INDEX [IX_customer_package_usage_transactions_salon_id_customer_id_occurred_at_utc] ON [dbo].[customer_package_usage_transactions]
(
	[salon_id] ASC,
	[customer_id] ASC,
	[occurred_at_utc] ASC
)WITH (PAD_INDEX = OFF, STATISTICS_NORECOMPUTE = OFF, SORT_IN_TEMPDB = OFF, DROP_EXISTING = OFF, ONLINE = OFF, ALLOW_ROW_LOCKS = ON, ALLOW_PAGE_LOCKS = ON, OPTIMIZE_FOR_SEQUENTIAL_KEY = OFF) ON [PRIMARY]
GO
SET ANSI_PADDING ON
GO
/****** Object:  Index [IX_customer_package_usage_transactions_salon_id_customer_package_id_idempotency_key]    Script Date: 21/11/2026 01:38:05 م ******/
CREATE UNIQUE NONCLUSTERED INDEX [IX_customer_package_usage_transactions_salon_id_customer_package_id_idempotency_key] ON [dbo].[customer_package_usage_transactions]
(
	[salon_id] ASC,
	[customer_package_id] ASC,
	[idempotency_key] ASC
)WITH (PAD_INDEX = OFF, STATISTICS_NORECOMPUTE = OFF, SORT_IN_TEMPDB = OFF, IGNORE_DUP_KEY = OFF, DROP_EXISTING = OFF, ONLINE = OFF, ALLOW_ROW_LOCKS = ON, ALLOW_PAGE_LOCKS = ON, OPTIMIZE_FOR_SEQUENTIAL_KEY = OFF) ON [PRIMARY]
GO
/****** Object:  Index [IX_customer_package_usage_transactions_salon_id_customer_package_id_reverses_transaction_id]    Script Date: 21/11/2026 01:38:05 م ******/
CREATE UNIQUE NONCLUSTERED INDEX [IX_customer_package_usage_transactions_salon_id_customer_package_id_reverses_transaction_id] ON [dbo].[customer_package_usage_transactions]
(
	[salon_id] ASC,
	[customer_package_id] ASC,
	[reverses_transaction_id] ASC
)
WHERE ([reverses_transaction_id] IS NOT NULL)
WITH (PAD_INDEX = OFF, STATISTICS_NORECOMPUTE = OFF, SORT_IN_TEMPDB = OFF, IGNORE_DUP_KEY = OFF, DROP_EXISTING = OFF, ONLINE = OFF, ALLOW_ROW_LOCKS = ON, ALLOW_PAGE_LOCKS = ON, OPTIMIZE_FOR_SEQUENTIAL_KEY = OFF) ON [PRIMARY]
GO
/****** Object:  Index [IX_customer_package_usage_transactions_salon_id_invoice_id_invoice_line_id]    Script Date: 21/11/2026 01:38:05 م ******/
CREATE NONCLUSTERED INDEX [IX_customer_package_usage_transactions_salon_id_invoice_id_invoice_line_id] ON [dbo].[customer_package_usage_transactions]
(
	[salon_id] ASC,
	[invoice_id] ASC,
	[invoice_line_id] ASC
)WITH (PAD_INDEX = OFF, STATISTICS_NORECOMPUTE = OFF, SORT_IN_TEMPDB = OFF, DROP_EXISTING = OFF, ONLINE = OFF, ALLOW_ROW_LOCKS = ON, ALLOW_PAGE_LOCKS = ON, OPTIMIZE_FOR_SEQUENTIAL_KEY = OFF) ON [PRIMARY]
GO
/****** Object:  Index [IX_customer_package_usage_transactions_salon_id_sales_return_id]    Script Date: 21/11/2026 01:38:05 م ******/
CREATE NONCLUSTERED INDEX [IX_customer_package_usage_transactions_salon_id_sales_return_id] ON [dbo].[customer_package_usage_transactions]
(
	[salon_id] ASC,
	[sales_return_id] ASC
)WITH (PAD_INDEX = OFF, STATISTICS_NORECOMPUTE = OFF, SORT_IN_TEMPDB = OFF, DROP_EXISTING = OFF, ONLINE = OFF, ALLOW_ROW_LOCKS = ON, ALLOW_PAGE_LOCKS = ON, OPTIMIZE_FOR_SEQUENTIAL_KEY = OFF) ON [PRIMARY]
GO
/****** Object:  Index [IX_customer_package_usage_transactions_service_id_salon_id]    Script Date: 21/11/2026 01:38:05 م ******/
CREATE NONCLUSTERED INDEX [IX_customer_package_usage_transactions_service_id_salon_id] ON [dbo].[customer_package_usage_transactions]
(
	[service_id] ASC,
	[salon_id] ASC
)WITH (PAD_INDEX = OFF, STATISTICS_NORECOMPUTE = OFF, SORT_IN_TEMPDB = OFF, DROP_EXISTING = OFF, ONLINE = OFF, ALLOW_ROW_LOCKS = ON, ALLOW_PAGE_LOCKS = ON, OPTIMIZE_FOR_SEQUENTIAL_KEY = OFF) ON [PRIMARY]
GO
/****** Object:  Index [IX_customer_packages_customer_id_salon_id]    Script Date: 21/11/2026 01:38:05 م ******/
CREATE NONCLUSTERED INDEX [IX_customer_packages_customer_id_salon_id] ON [dbo].[customer_packages]
(
	[customer_id] ASC,
	[salon_id] ASC
)WITH (PAD_INDEX = OFF, STATISTICS_NORECOMPUTE = OFF, SORT_IN_TEMPDB = OFF, DROP_EXISTING = OFF, ONLINE = OFF, ALLOW_ROW_LOCKS = ON, ALLOW_PAGE_LOCKS = ON, OPTIMIZE_FOR_SEQUENTIAL_KEY = OFF) ON [PRIMARY]
GO
/****** Object:  Index [IX_customer_packages_purchase_branch_id_salon_id]    Script Date: 21/11/2026 01:38:05 م ******/
CREATE NONCLUSTERED INDEX [IX_customer_packages_purchase_branch_id_salon_id] ON [dbo].[customer_packages]
(
	[purchase_branch_id] ASC,
	[salon_id] ASC
)WITH (PAD_INDEX = OFF, STATISTICS_NORECOMPUTE = OFF, SORT_IN_TEMPDB = OFF, DROP_EXISTING = OFF, ONLINE = OFF, ALLOW_ROW_LOCKS = ON, ALLOW_PAGE_LOCKS = ON, OPTIMIZE_FOR_SEQUENTIAL_KEY = OFF) ON [PRIMARY]
GO
/****** Object:  Index [IX_customer_packages_purchase_invoice_id_salon_id_purchase_branch_id]    Script Date: 21/11/2026 01:38:05 م ******/
CREATE NONCLUSTERED INDEX [IX_customer_packages_purchase_invoice_id_salon_id_purchase_branch_id] ON [dbo].[customer_packages]
(
	[purchase_invoice_id] ASC,
	[salon_id] ASC,
	[purchase_branch_id] ASC
)WITH (PAD_INDEX = OFF, STATISTICS_NORECOMPUTE = OFF, SORT_IN_TEMPDB = OFF, DROP_EXISTING = OFF, ONLINE = OFF, ALLOW_ROW_LOCKS = ON, ALLOW_PAGE_LOCKS = ON, OPTIMIZE_FOR_SEQUENTIAL_KEY = OFF) ON [PRIMARY]
GO
/****** Object:  Index [IX_customer_packages_purchase_invoice_line_id_salon_id_purchase_invoice_id]    Script Date: 21/11/2026 01:38:05 م ******/
CREATE NONCLUSTERED INDEX [IX_customer_packages_purchase_invoice_line_id_salon_id_purchase_invoice_id] ON [dbo].[customer_packages]
(
	[purchase_invoice_line_id] ASC,
	[salon_id] ASC,
	[purchase_invoice_id] ASC
)WITH (PAD_INDEX = OFF, STATISTICS_NORECOMPUTE = OFF, SORT_IN_TEMPDB = OFF, DROP_EXISTING = OFF, ONLINE = OFF, ALLOW_ROW_LOCKS = ON, ALLOW_PAGE_LOCKS = ON, OPTIMIZE_FOR_SEQUENTIAL_KEY = OFF) ON [PRIMARY]
GO
SET ANSI_PADDING ON
GO
/****** Object:  Index [IX_customer_packages_salon_id_customer_id_status_expiry_date]    Script Date: 21/11/2026 01:38:05 م ******/
CREATE NONCLUSTERED INDEX [IX_customer_packages_salon_id_customer_id_status_expiry_date] ON [dbo].[customer_packages]
(
	[salon_id] ASC,
	[customer_id] ASC,
	[status] ASC,
	[expiry_date] ASC
)WITH (PAD_INDEX = OFF, STATISTICS_NORECOMPUTE = OFF, SORT_IN_TEMPDB = OFF, DROP_EXISTING = OFF, ONLINE = OFF, ALLOW_ROW_LOCKS = ON, ALLOW_PAGE_LOCKS = ON, OPTIMIZE_FOR_SEQUENTIAL_KEY = OFF) ON [PRIMARY]
GO
/****** Object:  Index [IX_customer_packages_salon_id_purchase_branch_id_purchase_date]    Script Date: 21/11/2026 01:38:05 م ******/
CREATE NONCLUSTERED INDEX [IX_customer_packages_salon_id_purchase_branch_id_purchase_date] ON [dbo].[customer_packages]
(
	[salon_id] ASC,
	[purchase_branch_id] ASC,
	[purchase_date] ASC
)WITH (PAD_INDEX = OFF, STATISTICS_NORECOMPUTE = OFF, SORT_IN_TEMPDB = OFF, DROP_EXISTING = OFF, ONLINE = OFF, ALLOW_ROW_LOCKS = ON, ALLOW_PAGE_LOCKS = ON, OPTIMIZE_FOR_SEQUENTIAL_KEY = OFF) ON [PRIMARY]
GO
/****** Object:  Index [IX_customer_packages_salon_id_purchase_invoice_line_id]    Script Date: 21/11/2026 01:38:05 م ******/
CREATE UNIQUE NONCLUSTERED INDEX [IX_customer_packages_salon_id_purchase_invoice_line_id] ON [dbo].[customer_packages]
(
	[salon_id] ASC,
	[purchase_invoice_line_id] ASC
)WITH (PAD_INDEX = OFF, STATISTICS_NORECOMPUTE = OFF, SORT_IN_TEMPDB = OFF, IGNORE_DUP_KEY = OFF, DROP_EXISTING = OFF, ONLINE = OFF, ALLOW_ROW_LOCKS = ON, ALLOW_PAGE_LOCKS = ON, OPTIMIZE_FOR_SEQUENTIAL_KEY = OFF) ON [PRIMARY]
GO
/****** Object:  Index [IX_customer_packages_service_package_id_salon_id]    Script Date: 21/11/2026 01:38:05 م ******/
CREATE NONCLUSTERED INDEX [IX_customer_packages_service_package_id_salon_id] ON [dbo].[customer_packages]
(
	[service_package_id] ASC,
	[salon_id] ASC
)WITH (PAD_INDEX = OFF, STATISTICS_NORECOMPUTE = OFF, SORT_IN_TEMPDB = OFF, DROP_EXISTING = OFF, ONLINE = OFF, ALLOW_ROW_LOCKS = ON, ALLOW_PAGE_LOCKS = ON, OPTIMIZE_FOR_SEQUENTIAL_KEY = OFF) ON [PRIMARY]
GO
SET ANSI_PADDING ON
GO
/****** Object:  Index [IX_customer_password_reset_challenges_salon_id_login_normalized_created_at_utc]    Script Date: 21/11/2026 01:38:05 م ******/
CREATE NONCLUSTERED INDEX [IX_customer_password_reset_challenges_salon_id_login_normalized_created_at_utc] ON [dbo].[customer_password_reset_challenges]
(
	[salon_id] ASC,
	[login_normalized] ASC,
	[created_at_utc] ASC
)WITH (PAD_INDEX = OFF, STATISTICS_NORECOMPUTE = OFF, SORT_IN_TEMPDB = OFF, DROP_EXISTING = OFF, ONLINE = OFF, ALLOW_ROW_LOCKS = ON, ALLOW_PAGE_LOCKS = ON, OPTIMIZE_FOR_SEQUENTIAL_KEY = OFF) ON [PRIMARY]
GO
/****** Object:  Index [IX_customer_password_reset_challenges_user_id_expires_at_utc]    Script Date: 21/11/2026 01:38:05 م ******/
CREATE NONCLUSTERED INDEX [IX_customer_password_reset_challenges_user_id_expires_at_utc] ON [dbo].[customer_password_reset_challenges]
(
	[user_id] ASC,
	[expires_at_utc] ASC
)WITH (PAD_INDEX = OFF, STATISTICS_NORECOMPUTE = OFF, SORT_IN_TEMPDB = OFF, DROP_EXISTING = OFF, ONLINE = OFF, ALLOW_ROW_LOCKS = ON, ALLOW_PAGE_LOCKS = ON, OPTIMIZE_FOR_SEQUENTIAL_KEY = OFF) ON [PRIMARY]
GO
/****** Object:  Index [IX_customer_signup_challenges_default_branch_id_salon_id]    Script Date: 21/11/2026 01:38:05 م ******/
CREATE NONCLUSTERED INDEX [IX_customer_signup_challenges_default_branch_id_salon_id] ON [dbo].[customer_signup_challenges]
(
	[default_branch_id] ASC,
	[salon_id] ASC
)WITH (PAD_INDEX = OFF, STATISTICS_NORECOMPUTE = OFF, SORT_IN_TEMPDB = OFF, DROP_EXISTING = OFF, ONLINE = OFF, ALLOW_ROW_LOCKS = ON, ALLOW_PAGE_LOCKS = ON, OPTIMIZE_FOR_SEQUENTIAL_KEY = OFF) ON [PRIMARY]
GO
SET ANSI_PADDING ON
GO
/****** Object:  Index [IX_customer_signup_challenges_salon_id_mobile_normalized]    Script Date: 21/11/2026 01:38:05 م ******/
CREATE NONCLUSTERED INDEX [IX_customer_signup_challenges_salon_id_mobile_normalized] ON [dbo].[customer_signup_challenges]
(
	[salon_id] ASC,
	[mobile_normalized] ASC
)
WHERE ([consumed_at_utc] IS NULL AND [revoked_at_utc] IS NULL)
WITH (PAD_INDEX = OFF, STATISTICS_NORECOMPUTE = OFF, SORT_IN_TEMPDB = OFF, DROP_EXISTING = OFF, ONLINE = OFF, ALLOW_ROW_LOCKS = ON, ALLOW_PAGE_LOCKS = ON, OPTIMIZE_FOR_SEQUENTIAL_KEY = OFF) ON [PRIMARY]
GO
SET ANSI_PADDING ON
GO
/****** Object:  Index [IX_customer_signup_challenges_salon_id_mobile_normalized_created_at_utc]    Script Date: 21/11/2026 01:38:05 م ******/
CREATE NONCLUSTERED INDEX [IX_customer_signup_challenges_salon_id_mobile_normalized_created_at_utc] ON [dbo].[customer_signup_challenges]
(
	[salon_id] ASC,
	[mobile_normalized] ASC,
	[created_at_utc] ASC
)WITH (PAD_INDEX = OFF, STATISTICS_NORECOMPUTE = OFF, SORT_IN_TEMPDB = OFF, DROP_EXISTING = OFF, ONLINE = OFF, ALLOW_ROW_LOCKS = ON, ALLOW_PAGE_LOCKS = ON, OPTIMIZE_FOR_SEQUENTIAL_KEY = OFF) ON [PRIMARY]
GO
/****** Object:  Index [IX_customers_is_active_deleted_at_utc]    Script Date: 21/11/2026 01:38:05 م ******/
CREATE NONCLUSTERED INDEX [IX_customers_is_active_deleted_at_utc] ON [dbo].[customers]
(
	[is_active] ASC,
	[deleted_at_utc] ASC
)WITH (PAD_INDEX = OFF, STATISTICS_NORECOMPUTE = OFF, SORT_IN_TEMPDB = OFF, DROP_EXISTING = OFF, ONLINE = OFF, ALLOW_ROW_LOCKS = ON, ALLOW_PAGE_LOCKS = ON, OPTIMIZE_FOR_SEQUENTIAL_KEY = OFF) ON [PRIMARY]
GO
SET ANSI_PADDING ON
GO
/****** Object:  Index [IX_customers_salon_id_code]    Script Date: 21/11/2026 01:38:05 م ******/
CREATE UNIQUE NONCLUSTERED INDEX [IX_customers_salon_id_code] ON [dbo].[customers]
(
	[salon_id] ASC,
	[code] ASC
)
WHERE ([deleted_at_utc] IS NULL)
WITH (PAD_INDEX = OFF, STATISTICS_NORECOMPUTE = OFF, SORT_IN_TEMPDB = OFF, IGNORE_DUP_KEY = OFF, DROP_EXISTING = OFF, ONLINE = OFF, ALLOW_ROW_LOCKS = ON, ALLOW_PAGE_LOCKS = ON, OPTIMIZE_FOR_SEQUENTIAL_KEY = OFF) ON [PRIMARY]
GO
/****** Object:  Index [IX_customers_salon_id_date_of_birth]    Script Date: 21/11/2026 01:38:05 م ******/
CREATE NONCLUSTERED INDEX [IX_customers_salon_id_date_of_birth] ON [dbo].[customers]
(
	[salon_id] ASC,
	[date_of_birth] ASC
)WITH (PAD_INDEX = OFF, STATISTICS_NORECOMPUTE = OFF, SORT_IN_TEMPDB = OFF, DROP_EXISTING = OFF, ONLINE = OFF, ALLOW_ROW_LOCKS = ON, ALLOW_PAGE_LOCKS = ON, OPTIMIZE_FOR_SEQUENTIAL_KEY = OFF) ON [PRIMARY]
GO
SET ANSI_PADDING ON
GO
/****** Object:  Index [IX_customers_salon_id_email_normalized]    Script Date: 21/11/2026 01:38:05 م ******/
CREATE NONCLUSTERED INDEX [IX_customers_salon_id_email_normalized] ON [dbo].[customers]
(
	[salon_id] ASC,
	[email_normalized] ASC
)WITH (PAD_INDEX = OFF, STATISTICS_NORECOMPUTE = OFF, SORT_IN_TEMPDB = OFF, DROP_EXISTING = OFF, ONLINE = OFF, ALLOW_ROW_LOCKS = ON, ALLOW_PAGE_LOCKS = ON, OPTIMIZE_FOR_SEQUENTIAL_KEY = OFF) ON [PRIMARY]
GO
SET ANSI_PADDING ON
GO
/****** Object:  Index [IX_customers_salon_id_full_name]    Script Date: 21/11/2026 01:38:05 م ******/
CREATE NONCLUSTERED INDEX [IX_customers_salon_id_full_name] ON [dbo].[customers]
(
	[salon_id] ASC,
	[full_name] ASC
)WITH (PAD_INDEX = OFF, STATISTICS_NORECOMPUTE = OFF, SORT_IN_TEMPDB = OFF, DROP_EXISTING = OFF, ONLINE = OFF, ALLOW_ROW_LOCKS = ON, ALLOW_PAGE_LOCKS = ON, OPTIMIZE_FOR_SEQUENTIAL_KEY = OFF) ON [PRIMARY]
GO
/****** Object:  Index [IX_customers_salon_id_last_visit_at_utc]    Script Date: 21/11/2026 01:38:05 م ******/
CREATE NONCLUSTERED INDEX [IX_customers_salon_id_last_visit_at_utc] ON [dbo].[customers]
(
	[salon_id] ASC,
	[last_visit_at_utc] ASC
)WITH (PAD_INDEX = OFF, STATISTICS_NORECOMPUTE = OFF, SORT_IN_TEMPDB = OFF, DROP_EXISTING = OFF, ONLINE = OFF, ALLOW_ROW_LOCKS = ON, ALLOW_PAGE_LOCKS = ON, OPTIMIZE_FOR_SEQUENTIAL_KEY = OFF) ON [PRIMARY]
GO
SET ANSI_PADDING ON
GO
/****** Object:  Index [IX_customers_salon_id_mobile_normalized]    Script Date: 21/11/2026 01:38:05 م ******/
CREATE UNIQUE NONCLUSTERED INDEX [IX_customers_salon_id_mobile_normalized] ON [dbo].[customers]
(
	[salon_id] ASC,
	[mobile_normalized] ASC
)
WHERE ([deleted_at_utc] IS NULL)
WITH (PAD_INDEX = OFF, STATISTICS_NORECOMPUTE = OFF, SORT_IN_TEMPDB = OFF, IGNORE_DUP_KEY = OFF, DROP_EXISTING = OFF, ONLINE = OFF, ALLOW_ROW_LOCKS = ON, ALLOW_PAGE_LOCKS = ON, OPTIMIZE_FOR_SEQUENTIAL_KEY = OFF) ON [PRIMARY]
GO
/****** Object:  Index [IX_document_sequences_branch_id]    Script Date: 21/11/2026 01:38:05 م ******/
CREATE NONCLUSTERED INDEX [IX_document_sequences_branch_id] ON [dbo].[document_sequences]
(
	[branch_id] ASC
)WITH (PAD_INDEX = OFF, STATISTICS_NORECOMPUTE = OFF, SORT_IN_TEMPDB = OFF, DROP_EXISTING = OFF, ONLINE = OFF, ALLOW_ROW_LOCKS = ON, ALLOW_PAGE_LOCKS = ON, OPTIMIZE_FOR_SEQUENTIAL_KEY = OFF) ON [PRIMARY]
GO
/****** Object:  Index [IX_document_sequences_salon_id]    Script Date: 21/11/2026 01:38:05 م ******/
CREATE NONCLUSTERED INDEX [IX_document_sequences_salon_id] ON [dbo].[document_sequences]
(
	[salon_id] ASC
)WITH (PAD_INDEX = OFF, STATISTICS_NORECOMPUTE = OFF, SORT_IN_TEMPDB = OFF, DROP_EXISTING = OFF, ONLINE = OFF, ALLOW_ROW_LOCKS = ON, ALLOW_PAGE_LOCKS = ON, OPTIMIZE_FOR_SEQUENTIAL_KEY = OFF) ON [PRIMARY]
GO
SET ANSI_PADDING ON
GO
/****** Object:  Index [IX_document_sequences_scope_type_scope_id_document_type]    Script Date: 21/11/2026 01:38:05 م ******/
CREATE UNIQUE NONCLUSTERED INDEX [IX_document_sequences_scope_type_scope_id_document_type] ON [dbo].[document_sequences]
(
	[scope_type] ASC,
	[scope_id] ASC,
	[document_type] ASC
)WITH (PAD_INDEX = OFF, STATISTICS_NORECOMPUTE = OFF, SORT_IN_TEMPDB = OFF, IGNORE_DUP_KEY = OFF, DROP_EXISTING = OFF, ONLINE = OFF, ALLOW_ROW_LOCKS = ON, ALLOW_PAGE_LOCKS = ON, OPTIMIZE_FOR_SEQUENTIAL_KEY = OFF) ON [PRIMARY]
GO
/****** Object:  Index [IX_employee_availability_rules_branch_id_salon_id]    Script Date: 21/11/2026 01:38:05 م ******/
CREATE NONCLUSTERED INDEX [IX_employee_availability_rules_branch_id_salon_id] ON [dbo].[employee_availability_rules]
(
	[branch_id] ASC,
	[salon_id] ASC
)WITH (PAD_INDEX = OFF, STATISTICS_NORECOMPUTE = OFF, SORT_IN_TEMPDB = OFF, DROP_EXISTING = OFF, ONLINE = OFF, ALLOW_ROW_LOCKS = ON, ALLOW_PAGE_LOCKS = ON, OPTIMIZE_FOR_SEQUENTIAL_KEY = OFF) ON [PRIMARY]
GO
/****** Object:  Index [IX_employee_availability_rules_employee_id_salon_id]    Script Date: 21/11/2026 01:38:05 م ******/
CREATE NONCLUSTERED INDEX [IX_employee_availability_rules_employee_id_salon_id] ON [dbo].[employee_availability_rules]
(
	[employee_id] ASC,
	[salon_id] ASC
)WITH (PAD_INDEX = OFF, STATISTICS_NORECOMPUTE = OFF, SORT_IN_TEMPDB = OFF, DROP_EXISTING = OFF, ONLINE = OFF, ALLOW_ROW_LOCKS = ON, ALLOW_PAGE_LOCKS = ON, OPTIMIZE_FOR_SEQUENTIAL_KEY = OFF) ON [PRIMARY]
GO
/****** Object:  Index [IX_employee_availability_rules_is_active_deleted_at_utc]    Script Date: 21/11/2026 01:38:05 م ******/
CREATE NONCLUSTERED INDEX [IX_employee_availability_rules_is_active_deleted_at_utc] ON [dbo].[employee_availability_rules]
(
	[is_active] ASC,
	[deleted_at_utc] ASC
)WITH (PAD_INDEX = OFF, STATISTICS_NORECOMPUTE = OFF, SORT_IN_TEMPDB = OFF, DROP_EXISTING = OFF, ONLINE = OFF, ALLOW_ROW_LOCKS = ON, ALLOW_PAGE_LOCKS = ON, OPTIMIZE_FOR_SEQUENTIAL_KEY = OFF) ON [PRIMARY]
GO
/****** Object:  Index [IX_employee_availability_rules_salon_id_employee_id_branch_id_day_of_week_effective_from]    Script Date: 21/11/2026 01:38:05 م ******/
CREATE NONCLUSTERED INDEX [IX_employee_availability_rules_salon_id_employee_id_branch_id_day_of_week_effective_from] ON [dbo].[employee_availability_rules]
(
	[salon_id] ASC,
	[employee_id] ASC,
	[branch_id] ASC,
	[day_of_week] ASC,
	[effective_from] ASC
)WITH (PAD_INDEX = OFF, STATISTICS_NORECOMPUTE = OFF, SORT_IN_TEMPDB = OFF, DROP_EXISTING = OFF, ONLINE = OFF, ALLOW_ROW_LOCKS = ON, ALLOW_PAGE_LOCKS = ON, OPTIMIZE_FOR_SEQUENTIAL_KEY = OFF) ON [PRIMARY]
GO
/****** Object:  Index [IX_employee_branch_assignments_branch_id_salon_id]    Script Date: 21/11/2026 01:38:05 م ******/
CREATE NONCLUSTERED INDEX [IX_employee_branch_assignments_branch_id_salon_id] ON [dbo].[employee_branch_assignments]
(
	[branch_id] ASC,
	[salon_id] ASC
)WITH (PAD_INDEX = OFF, STATISTICS_NORECOMPUTE = OFF, SORT_IN_TEMPDB = OFF, DROP_EXISTING = OFF, ONLINE = OFF, ALLOW_ROW_LOCKS = ON, ALLOW_PAGE_LOCKS = ON, OPTIMIZE_FOR_SEQUENTIAL_KEY = OFF) ON [PRIMARY]
GO
/****** Object:  Index [IX_employee_branch_assignments_employee_id_salon_id]    Script Date: 21/11/2026 01:38:05 م ******/
CREATE NONCLUSTERED INDEX [IX_employee_branch_assignments_employee_id_salon_id] ON [dbo].[employee_branch_assignments]
(
	[employee_id] ASC,
	[salon_id] ASC
)WITH (PAD_INDEX = OFF, STATISTICS_NORECOMPUTE = OFF, SORT_IN_TEMPDB = OFF, DROP_EXISTING = OFF, ONLINE = OFF, ALLOW_ROW_LOCKS = ON, ALLOW_PAGE_LOCKS = ON, OPTIMIZE_FOR_SEQUENTIAL_KEY = OFF) ON [PRIMARY]
GO
/****** Object:  Index [IX_employee_branch_assignments_is_active_deleted_at_utc]    Script Date: 21/11/2026 01:38:05 م ******/
CREATE NONCLUSTERED INDEX [IX_employee_branch_assignments_is_active_deleted_at_utc] ON [dbo].[employee_branch_assignments]
(
	[is_active] ASC,
	[deleted_at_utc] ASC
)WITH (PAD_INDEX = OFF, STATISTICS_NORECOMPUTE = OFF, SORT_IN_TEMPDB = OFF, DROP_EXISTING = OFF, ONLINE = OFF, ALLOW_ROW_LOCKS = ON, ALLOW_PAGE_LOCKS = ON, OPTIMIZE_FOR_SEQUENTIAL_KEY = OFF) ON [PRIMARY]
GO
/****** Object:  Index [IX_employee_branch_assignments_salon_id_employee_id_branch_id]    Script Date: 21/11/2026 01:38:05 م ******/
CREATE UNIQUE NONCLUSTERED INDEX [IX_employee_branch_assignments_salon_id_employee_id_branch_id] ON [dbo].[employee_branch_assignments]
(
	[salon_id] ASC,
	[employee_id] ASC,
	[branch_id] ASC
)
WHERE ([deleted_at_utc] IS NULL)
WITH (PAD_INDEX = OFF, STATISTICS_NORECOMPUTE = OFF, SORT_IN_TEMPDB = OFF, IGNORE_DUP_KEY = OFF, DROP_EXISTING = OFF, ONLINE = OFF, ALLOW_ROW_LOCKS = ON, ALLOW_PAGE_LOCKS = ON, OPTIMIZE_FOR_SEQUENTIAL_KEY = OFF) ON [PRIMARY]
GO
/****** Object:  Index [IX_employee_branch_assignments_salon_id_employee_id_is_active_is_primary]    Script Date: 21/11/2026 01:38:05 م ******/
CREATE NONCLUSTERED INDEX [IX_employee_branch_assignments_salon_id_employee_id_is_active_is_primary] ON [dbo].[employee_branch_assignments]
(
	[salon_id] ASC,
	[employee_id] ASC,
	[is_active] ASC,
	[is_primary] ASC
)WITH (PAD_INDEX = OFF, STATISTICS_NORECOMPUTE = OFF, SORT_IN_TEMPDB = OFF, DROP_EXISTING = OFF, ONLINE = OFF, ALLOW_ROW_LOCKS = ON, ALLOW_PAGE_LOCKS = ON, OPTIMIZE_FOR_SEQUENTIAL_KEY = OFF) ON [PRIMARY]
GO
/****** Object:  Index [IX_employee_commissions_commission_rule_id_salon_id]    Script Date: 21/11/2026 01:38:05 م ******/
CREATE NONCLUSTERED INDEX [IX_employee_commissions_commission_rule_id_salon_id] ON [dbo].[employee_commissions]
(
	[commission_rule_id] ASC,
	[salon_id] ASC
)WITH (PAD_INDEX = OFF, STATISTICS_NORECOMPUTE = OFF, SORT_IN_TEMPDB = OFF, DROP_EXISTING = OFF, ONLINE = OFF, ALLOW_ROW_LOCKS = ON, ALLOW_PAGE_LOCKS = ON, OPTIMIZE_FOR_SEQUENTIAL_KEY = OFF) ON [PRIMARY]
GO
/****** Object:  Index [IX_employee_commissions_employee_id_salon_id]    Script Date: 21/11/2026 01:38:05 م ******/
CREATE NONCLUSTERED INDEX [IX_employee_commissions_employee_id_salon_id] ON [dbo].[employee_commissions]
(
	[employee_id] ASC,
	[salon_id] ASC
)WITH (PAD_INDEX = OFF, STATISTICS_NORECOMPUTE = OFF, SORT_IN_TEMPDB = OFF, DROP_EXISTING = OFF, ONLINE = OFF, ALLOW_ROW_LOCKS = ON, ALLOW_PAGE_LOCKS = ON, OPTIMIZE_FOR_SEQUENTIAL_KEY = OFF) ON [PRIMARY]
GO
/****** Object:  Index [IX_employee_commissions_invoice_id_salon_id_branch_id]    Script Date: 21/11/2026 01:38:05 م ******/
CREATE NONCLUSTERED INDEX [IX_employee_commissions_invoice_id_salon_id_branch_id] ON [dbo].[employee_commissions]
(
	[invoice_id] ASC,
	[salon_id] ASC,
	[branch_id] ASC
)WITH (PAD_INDEX = OFF, STATISTICS_NORECOMPUTE = OFF, SORT_IN_TEMPDB = OFF, DROP_EXISTING = OFF, ONLINE = OFF, ALLOW_ROW_LOCKS = ON, ALLOW_PAGE_LOCKS = ON, OPTIMIZE_FOR_SEQUENTIAL_KEY = OFF) ON [PRIMARY]
GO
/****** Object:  Index [IX_employee_commissions_invoice_line_employee_id_salon_id_invoice_id_invoice_line_id_employee_id]    Script Date: 21/11/2026 01:38:05 م ******/
CREATE NONCLUSTERED INDEX [IX_employee_commissions_invoice_line_employee_id_salon_id_invoice_id_invoice_line_id_employee_id] ON [dbo].[employee_commissions]
(
	[invoice_line_employee_id] ASC,
	[salon_id] ASC,
	[invoice_id] ASC,
	[invoice_line_id] ASC,
	[employee_id] ASC
)WITH (PAD_INDEX = OFF, STATISTICS_NORECOMPUTE = OFF, SORT_IN_TEMPDB = OFF, DROP_EXISTING = OFF, ONLINE = OFF, ALLOW_ROW_LOCKS = ON, ALLOW_PAGE_LOCKS = ON, OPTIMIZE_FOR_SEQUENTIAL_KEY = OFF) ON [PRIMARY]
GO
/****** Object:  Index [IX_employee_commissions_invoice_line_id_salon_id_invoice_id]    Script Date: 21/11/2026 01:38:05 م ******/
CREATE NONCLUSTERED INDEX [IX_employee_commissions_invoice_line_id_salon_id_invoice_id] ON [dbo].[employee_commissions]
(
	[invoice_line_id] ASC,
	[salon_id] ASC,
	[invoice_id] ASC
)WITH (PAD_INDEX = OFF, STATISTICS_NORECOMPUTE = OFF, SORT_IN_TEMPDB = OFF, DROP_EXISTING = OFF, ONLINE = OFF, ALLOW_ROW_LOCKS = ON, ALLOW_PAGE_LOCKS = ON, OPTIMIZE_FOR_SEQUENTIAL_KEY = OFF) ON [PRIMARY]
GO
/****** Object:  Index [IX_employee_commissions_reverses_commission_id_salon_id]    Script Date: 21/11/2026 01:38:05 م ******/
CREATE UNIQUE NONCLUSTERED INDEX [IX_employee_commissions_reverses_commission_id_salon_id] ON [dbo].[employee_commissions]
(
	[reverses_commission_id] ASC,
	[salon_id] ASC
)
WHERE ([reverses_commission_id] IS NOT NULL)
WITH (PAD_INDEX = OFF, STATISTICS_NORECOMPUTE = OFF, SORT_IN_TEMPDB = OFF, IGNORE_DUP_KEY = OFF, DROP_EXISTING = OFF, ONLINE = OFF, ALLOW_ROW_LOCKS = ON, ALLOW_PAGE_LOCKS = ON, OPTIMIZE_FOR_SEQUENTIAL_KEY = OFF) ON [PRIMARY]
GO
SET ANSI_PADDING ON
GO
/****** Object:  Index [IX_employee_commissions_salon_id_employee_id_local_business_date_status]    Script Date: 21/11/2026 01:38:05 م ******/
CREATE NONCLUSTERED INDEX [IX_employee_commissions_salon_id_employee_id_local_business_date_status] ON [dbo].[employee_commissions]
(
	[salon_id] ASC,
	[employee_id] ASC,
	[local_business_date] ASC,
	[status] ASC
)WITH (PAD_INDEX = OFF, STATISTICS_NORECOMPUTE = OFF, SORT_IN_TEMPDB = OFF, DROP_EXISTING = OFF, ONLINE = OFF, ALLOW_ROW_LOCKS = ON, ALLOW_PAGE_LOCKS = ON, OPTIMIZE_FOR_SEQUENTIAL_KEY = OFF) ON [PRIMARY]
GO
/****** Object:  Index [IX_employee_commissions_salon_id_invoice_line_employee_id]    Script Date: 21/11/2026 01:38:05 م ******/
CREATE UNIQUE NONCLUSTERED INDEX [IX_employee_commissions_salon_id_invoice_line_employee_id] ON [dbo].[employee_commissions]
(
	[salon_id] ASC,
	[invoice_line_employee_id] ASC
)
WHERE ([reverses_commission_id] IS NULL)
WITH (PAD_INDEX = OFF, STATISTICS_NORECOMPUTE = OFF, SORT_IN_TEMPDB = OFF, IGNORE_DUP_KEY = OFF, DROP_EXISTING = OFF, ONLINE = OFF, ALLOW_ROW_LOCKS = ON, ALLOW_PAGE_LOCKS = ON, OPTIMIZE_FOR_SEQUENTIAL_KEY = OFF) ON [PRIMARY]
GO
/****** Object:  Index [IX_employee_shifts_branch_id_salon_id]    Script Date: 21/11/2026 01:38:05 م ******/
CREATE NONCLUSTERED INDEX [IX_employee_shifts_branch_id_salon_id] ON [dbo].[employee_shifts]
(
	[branch_id] ASC,
	[salon_id] ASC
)WITH (PAD_INDEX = OFF, STATISTICS_NORECOMPUTE = OFF, SORT_IN_TEMPDB = OFF, DROP_EXISTING = OFF, ONLINE = OFF, ALLOW_ROW_LOCKS = ON, ALLOW_PAGE_LOCKS = ON, OPTIMIZE_FOR_SEQUENTIAL_KEY = OFF) ON [PRIMARY]
GO
/****** Object:  Index [IX_employee_shifts_employee_id_salon_id]    Script Date: 21/11/2026 01:38:05 م ******/
CREATE NONCLUSTERED INDEX [IX_employee_shifts_employee_id_salon_id] ON [dbo].[employee_shifts]
(
	[employee_id] ASC,
	[salon_id] ASC
)WITH (PAD_INDEX = OFF, STATISTICS_NORECOMPUTE = OFF, SORT_IN_TEMPDB = OFF, DROP_EXISTING = OFF, ONLINE = OFF, ALLOW_ROW_LOCKS = ON, ALLOW_PAGE_LOCKS = ON, OPTIMIZE_FOR_SEQUENTIAL_KEY = OFF) ON [PRIMARY]
GO
/****** Object:  Index [IX_employee_shifts_is_active_deleted_at_utc]    Script Date: 21/11/2026 01:38:05 م ******/
CREATE NONCLUSTERED INDEX [IX_employee_shifts_is_active_deleted_at_utc] ON [dbo].[employee_shifts]
(
	[is_active] ASC,
	[deleted_at_utc] ASC
)WITH (PAD_INDEX = OFF, STATISTICS_NORECOMPUTE = OFF, SORT_IN_TEMPDB = OFF, DROP_EXISTING = OFF, ONLINE = OFF, ALLOW_ROW_LOCKS = ON, ALLOW_PAGE_LOCKS = ON, OPTIMIZE_FOR_SEQUENTIAL_KEY = OFF) ON [PRIMARY]
GO
/****** Object:  Index [IX_employee_shifts_salon_id_branch_id_shift_date]    Script Date: 21/11/2026 01:38:05 م ******/
CREATE NONCLUSTERED INDEX [IX_employee_shifts_salon_id_branch_id_shift_date] ON [dbo].[employee_shifts]
(
	[salon_id] ASC,
	[branch_id] ASC,
	[shift_date] ASC
)WITH (PAD_INDEX = OFF, STATISTICS_NORECOMPUTE = OFF, SORT_IN_TEMPDB = OFF, DROP_EXISTING = OFF, ONLINE = OFF, ALLOW_ROW_LOCKS = ON, ALLOW_PAGE_LOCKS = ON, OPTIMIZE_FOR_SEQUENTIAL_KEY = OFF) ON [PRIMARY]
GO
/****** Object:  Index [IX_employee_shifts_salon_id_employee_id_shift_date_start_time]    Script Date: 21/11/2026 01:38:05 م ******/
CREATE NONCLUSTERED INDEX [IX_employee_shifts_salon_id_employee_id_shift_date_start_time] ON [dbo].[employee_shifts]
(
	[salon_id] ASC,
	[employee_id] ASC,
	[shift_date] ASC,
	[start_time] ASC
)WITH (PAD_INDEX = OFF, STATISTICS_NORECOMPUTE = OFF, SORT_IN_TEMPDB = OFF, DROP_EXISTING = OFF, ONLINE = OFF, ALLOW_ROW_LOCKS = ON, ALLOW_PAGE_LOCKS = ON, OPTIMIZE_FOR_SEQUENTIAL_KEY = OFF) ON [PRIMARY]
GO
/****** Object:  Index [IX_employee_skills_employee_id_salon_id]    Script Date: 21/11/2026 01:38:05 م ******/
CREATE NONCLUSTERED INDEX [IX_employee_skills_employee_id_salon_id] ON [dbo].[employee_skills]
(
	[employee_id] ASC,
	[salon_id] ASC
)WITH (PAD_INDEX = OFF, STATISTICS_NORECOMPUTE = OFF, SORT_IN_TEMPDB = OFF, DROP_EXISTING = OFF, ONLINE = OFF, ALLOW_ROW_LOCKS = ON, ALLOW_PAGE_LOCKS = ON, OPTIMIZE_FOR_SEQUENTIAL_KEY = OFF) ON [PRIMARY]
GO
/****** Object:  Index [IX_employee_skills_is_active_deleted_at_utc]    Script Date: 21/11/2026 01:38:05 م ******/
CREATE NONCLUSTERED INDEX [IX_employee_skills_is_active_deleted_at_utc] ON [dbo].[employee_skills]
(
	[is_active] ASC,
	[deleted_at_utc] ASC
)WITH (PAD_INDEX = OFF, STATISTICS_NORECOMPUTE = OFF, SORT_IN_TEMPDB = OFF, DROP_EXISTING = OFF, ONLINE = OFF, ALLOW_ROW_LOCKS = ON, ALLOW_PAGE_LOCKS = ON, OPTIMIZE_FOR_SEQUENTIAL_KEY = OFF) ON [PRIMARY]
GO
/****** Object:  Index [IX_employee_skills_salon_id_employee_id_service_id]    Script Date: 21/11/2026 01:38:05 م ******/
CREATE UNIQUE NONCLUSTERED INDEX [IX_employee_skills_salon_id_employee_id_service_id] ON [dbo].[employee_skills]
(
	[salon_id] ASC,
	[employee_id] ASC,
	[service_id] ASC
)
WHERE ([deleted_at_utc] IS NULL)
WITH (PAD_INDEX = OFF, STATISTICS_NORECOMPUTE = OFF, SORT_IN_TEMPDB = OFF, IGNORE_DUP_KEY = OFF, DROP_EXISTING = OFF, ONLINE = OFF, ALLOW_ROW_LOCKS = ON, ALLOW_PAGE_LOCKS = ON, OPTIMIZE_FOR_SEQUENTIAL_KEY = OFF) ON [PRIMARY]
GO
/****** Object:  Index [IX_employee_skills_service_id_salon_id]    Script Date: 21/11/2026 01:38:05 م ******/
CREATE NONCLUSTERED INDEX [IX_employee_skills_service_id_salon_id] ON [dbo].[employee_skills]
(
	[service_id] ASC,
	[salon_id] ASC
)WITH (PAD_INDEX = OFF, STATISTICS_NORECOMPUTE = OFF, SORT_IN_TEMPDB = OFF, DROP_EXISTING = OFF, ONLINE = OFF, ALLOW_ROW_LOCKS = ON, ALLOW_PAGE_LOCKS = ON, OPTIMIZE_FOR_SEQUENTIAL_KEY = OFF) ON [PRIMARY]
GO
/****** Object:  Index [IX_employee_time_off_branch_id_salon_id]    Script Date: 21/11/2026 01:38:05 م ******/
CREATE NONCLUSTERED INDEX [IX_employee_time_off_branch_id_salon_id] ON [dbo].[employee_time_off]
(
	[branch_id] ASC,
	[salon_id] ASC
)WITH (PAD_INDEX = OFF, STATISTICS_NORECOMPUTE = OFF, SORT_IN_TEMPDB = OFF, DROP_EXISTING = OFF, ONLINE = OFF, ALLOW_ROW_LOCKS = ON, ALLOW_PAGE_LOCKS = ON, OPTIMIZE_FOR_SEQUENTIAL_KEY = OFF) ON [PRIMARY]
GO
/****** Object:  Index [IX_employee_time_off_employee_id_salon_id]    Script Date: 21/11/2026 01:38:05 م ******/
CREATE NONCLUSTERED INDEX [IX_employee_time_off_employee_id_salon_id] ON [dbo].[employee_time_off]
(
	[employee_id] ASC,
	[salon_id] ASC
)WITH (PAD_INDEX = OFF, STATISTICS_NORECOMPUTE = OFF, SORT_IN_TEMPDB = OFF, DROP_EXISTING = OFF, ONLINE = OFF, ALLOW_ROW_LOCKS = ON, ALLOW_PAGE_LOCKS = ON, OPTIMIZE_FOR_SEQUENTIAL_KEY = OFF) ON [PRIMARY]
GO
/****** Object:  Index [IX_employee_time_off_is_active_deleted_at_utc]    Script Date: 21/11/2026 01:38:05 م ******/
CREATE NONCLUSTERED INDEX [IX_employee_time_off_is_active_deleted_at_utc] ON [dbo].[employee_time_off]
(
	[is_active] ASC,
	[deleted_at_utc] ASC
)WITH (PAD_INDEX = OFF, STATISTICS_NORECOMPUTE = OFF, SORT_IN_TEMPDB = OFF, DROP_EXISTING = OFF, ONLINE = OFF, ALLOW_ROW_LOCKS = ON, ALLOW_PAGE_LOCKS = ON, OPTIMIZE_FOR_SEQUENTIAL_KEY = OFF) ON [PRIMARY]
GO
/****** Object:  Index [IX_employee_time_off_salon_id_employee_id_start_date_end_date]    Script Date: 21/11/2026 01:38:05 م ******/
CREATE NONCLUSTERED INDEX [IX_employee_time_off_salon_id_employee_id_start_date_end_date] ON [dbo].[employee_time_off]
(
	[salon_id] ASC,
	[employee_id] ASC,
	[start_date] ASC,
	[end_date] ASC
)WITH (PAD_INDEX = OFF, STATISTICS_NORECOMPUTE = OFF, SORT_IN_TEMPDB = OFF, DROP_EXISTING = OFF, ONLINE = OFF, ALLOW_ROW_LOCKS = ON, ALLOW_PAGE_LOCKS = ON, OPTIMIZE_FOR_SEQUENTIAL_KEY = OFF) ON [PRIMARY]
GO
/****** Object:  Index [IX_employees_is_active_deleted_at_utc]    Script Date: 21/11/2026 01:38:05 م ******/
CREATE NONCLUSTERED INDEX [IX_employees_is_active_deleted_at_utc] ON [dbo].[employees]
(
	[is_active] ASC,
	[deleted_at_utc] ASC
)WITH (PAD_INDEX = OFF, STATISTICS_NORECOMPUTE = OFF, SORT_IN_TEMPDB = OFF, DROP_EXISTING = OFF, ONLINE = OFF, ALLOW_ROW_LOCKS = ON, ALLOW_PAGE_LOCKS = ON, OPTIMIZE_FOR_SEQUENTIAL_KEY = OFF) ON [PRIMARY]
GO
SET ANSI_PADDING ON
GO
/****** Object:  Index [IX_employees_salon_id_code]    Script Date: 21/11/2026 01:38:05 م ******/
CREATE UNIQUE NONCLUSTERED INDEX [IX_employees_salon_id_code] ON [dbo].[employees]
(
	[salon_id] ASC,
	[code] ASC
)
WHERE ([deleted_at_utc] IS NULL)
WITH (PAD_INDEX = OFF, STATISTICS_NORECOMPUTE = OFF, SORT_IN_TEMPDB = OFF, IGNORE_DUP_KEY = OFF, DROP_EXISTING = OFF, ONLINE = OFF, ALLOW_ROW_LOCKS = ON, ALLOW_PAGE_LOCKS = ON, OPTIMIZE_FOR_SEQUENTIAL_KEY = OFF) ON [PRIMARY]
GO
SET ANSI_PADDING ON
GO
/****** Object:  Index [IX_employees_salon_id_email_normalized]    Script Date: 21/11/2026 01:38:05 م ******/
CREATE UNIQUE NONCLUSTERED INDEX [IX_employees_salon_id_email_normalized] ON [dbo].[employees]
(
	[salon_id] ASC,
	[email_normalized] ASC
)
WHERE ([email_normalized] IS NOT NULL AND [deleted_at_utc] IS NULL)
WITH (PAD_INDEX = OFF, STATISTICS_NORECOMPUTE = OFF, SORT_IN_TEMPDB = OFF, IGNORE_DUP_KEY = OFF, DROP_EXISTING = OFF, ONLINE = OFF, ALLOW_ROW_LOCKS = ON, ALLOW_PAGE_LOCKS = ON, OPTIMIZE_FOR_SEQUENTIAL_KEY = OFF) ON [PRIMARY]
GO
SET ANSI_PADDING ON
GO
/****** Object:  Index [IX_employees_salon_id_mobile_normalized]    Script Date: 21/11/2026 01:38:05 م ******/
CREATE UNIQUE NONCLUSTERED INDEX [IX_employees_salon_id_mobile_normalized] ON [dbo].[employees]
(
	[salon_id] ASC,
	[mobile_normalized] ASC
)
WHERE ([mobile_normalized] IS NOT NULL AND [deleted_at_utc] IS NULL)
WITH (PAD_INDEX = OFF, STATISTICS_NORECOMPUTE = OFF, SORT_IN_TEMPDB = OFF, IGNORE_DUP_KEY = OFF, DROP_EXISTING = OFF, ONLINE = OFF, ALLOW_ROW_LOCKS = ON, ALLOW_PAGE_LOCKS = ON, OPTIMIZE_FOR_SEQUENTIAL_KEY = OFF) ON [PRIMARY]
GO
SET ANSI_PADDING ON
GO
/****** Object:  Index [IX_employees_salon_id_name_english]    Script Date: 21/11/2026 01:38:05 م ******/
CREATE NONCLUSTERED INDEX [IX_employees_salon_id_name_english] ON [dbo].[employees]
(
	[salon_id] ASC,
	[name_english] ASC
)WITH (PAD_INDEX = OFF, STATISTICS_NORECOMPUTE = OFF, SORT_IN_TEMPDB = OFF, DROP_EXISTING = OFF, ONLINE = OFF, ALLOW_ROW_LOCKS = ON, ALLOW_PAGE_LOCKS = ON, OPTIMIZE_FOR_SEQUENTIAL_KEY = OFF) ON [PRIMARY]
GO
/****** Object:  Index [IX_goods_receipt_lines_goods_receipt_id_salon_id_purchase_order_id]    Script Date: 21/11/2026 01:38:05 م ******/
CREATE NONCLUSTERED INDEX [IX_goods_receipt_lines_goods_receipt_id_salon_id_purchase_order_id] ON [dbo].[goods_receipt_lines]
(
	[goods_receipt_id] ASC,
	[salon_id] ASC,
	[purchase_order_id] ASC
)WITH (PAD_INDEX = OFF, STATISTICS_NORECOMPUTE = OFF, SORT_IN_TEMPDB = OFF, DROP_EXISTING = OFF, ONLINE = OFF, ALLOW_ROW_LOCKS = ON, ALLOW_PAGE_LOCKS = ON, OPTIMIZE_FOR_SEQUENTIAL_KEY = OFF) ON [PRIMARY]
GO
/****** Object:  Index [IX_goods_receipt_lines_product_id_salon_id]    Script Date: 21/11/2026 01:38:05 م ******/
CREATE NONCLUSTERED INDEX [IX_goods_receipt_lines_product_id_salon_id] ON [dbo].[goods_receipt_lines]
(
	[product_id] ASC,
	[salon_id] ASC
)WITH (PAD_INDEX = OFF, STATISTICS_NORECOMPUTE = OFF, SORT_IN_TEMPDB = OFF, DROP_EXISTING = OFF, ONLINE = OFF, ALLOW_ROW_LOCKS = ON, ALLOW_PAGE_LOCKS = ON, OPTIMIZE_FOR_SEQUENTIAL_KEY = OFF) ON [PRIMARY]
GO
/****** Object:  Index [IX_goods_receipt_lines_purchase_order_line_id_salon_id_purchase_order_id_product_id]    Script Date: 21/11/2026 01:38:05 م ******/
CREATE NONCLUSTERED INDEX [IX_goods_receipt_lines_purchase_order_line_id_salon_id_purchase_order_id_product_id] ON [dbo].[goods_receipt_lines]
(
	[purchase_order_line_id] ASC,
	[salon_id] ASC,
	[purchase_order_id] ASC,
	[product_id] ASC
)WITH (PAD_INDEX = OFF, STATISTICS_NORECOMPUTE = OFF, SORT_IN_TEMPDB = OFF, DROP_EXISTING = OFF, ONLINE = OFF, ALLOW_ROW_LOCKS = ON, ALLOW_PAGE_LOCKS = ON, OPTIMIZE_FOR_SEQUENTIAL_KEY = OFF) ON [PRIMARY]
GO
/****** Object:  Index [IX_goods_receipt_lines_salon_id_goods_receipt_id_display_order]    Script Date: 21/11/2026 01:38:05 م ******/
CREATE UNIQUE NONCLUSTERED INDEX [IX_goods_receipt_lines_salon_id_goods_receipt_id_display_order] ON [dbo].[goods_receipt_lines]
(
	[salon_id] ASC,
	[goods_receipt_id] ASC,
	[display_order] ASC
)WITH (PAD_INDEX = OFF, STATISTICS_NORECOMPUTE = OFF, SORT_IN_TEMPDB = OFF, IGNORE_DUP_KEY = OFF, DROP_EXISTING = OFF, ONLINE = OFF, ALLOW_ROW_LOCKS = ON, ALLOW_PAGE_LOCKS = ON, OPTIMIZE_FOR_SEQUENTIAL_KEY = OFF) ON [PRIMARY]
GO
/****** Object:  Index [IX_goods_receipt_lines_salon_id_goods_receipt_id_purchase_order_line_id]    Script Date: 21/11/2026 01:38:05 م ******/
CREATE UNIQUE NONCLUSTERED INDEX [IX_goods_receipt_lines_salon_id_goods_receipt_id_purchase_order_line_id] ON [dbo].[goods_receipt_lines]
(
	[salon_id] ASC,
	[goods_receipt_id] ASC,
	[purchase_order_line_id] ASC
)WITH (PAD_INDEX = OFF, STATISTICS_NORECOMPUTE = OFF, SORT_IN_TEMPDB = OFF, IGNORE_DUP_KEY = OFF, DROP_EXISTING = OFF, ONLINE = OFF, ALLOW_ROW_LOCKS = ON, ALLOW_PAGE_LOCKS = ON, OPTIMIZE_FOR_SEQUENTIAL_KEY = OFF) ON [PRIMARY]
GO
/****** Object:  Index [IX_goods_receipt_status_history_goods_receipt_id_salon_id]    Script Date: 21/11/2026 01:38:05 م ******/
CREATE NONCLUSTERED INDEX [IX_goods_receipt_status_history_goods_receipt_id_salon_id] ON [dbo].[goods_receipt_status_history]
(
	[goods_receipt_id] ASC,
	[salon_id] ASC
)WITH (PAD_INDEX = OFF, STATISTICS_NORECOMPUTE = OFF, SORT_IN_TEMPDB = OFF, DROP_EXISTING = OFF, ONLINE = OFF, ALLOW_ROW_LOCKS = ON, ALLOW_PAGE_LOCKS = ON, OPTIMIZE_FOR_SEQUENTIAL_KEY = OFF) ON [PRIMARY]
GO
/****** Object:  Index [IX_goods_receipt_status_history_salon_id_goods_receipt_id_changed_at_utc]    Script Date: 21/11/2026 01:38:05 م ******/
CREATE NONCLUSTERED INDEX [IX_goods_receipt_status_history_salon_id_goods_receipt_id_changed_at_utc] ON [dbo].[goods_receipt_status_history]
(
	[salon_id] ASC,
	[goods_receipt_id] ASC,
	[changed_at_utc] ASC
)WITH (PAD_INDEX = OFF, STATISTICS_NORECOMPUTE = OFF, SORT_IN_TEMPDB = OFF, DROP_EXISTING = OFF, ONLINE = OFF, ALLOW_ROW_LOCKS = ON, ALLOW_PAGE_LOCKS = ON, OPTIMIZE_FOR_SEQUENTIAL_KEY = OFF) ON [PRIMARY]
GO
/****** Object:  Index [IX_goods_receipts_branch_id_salon_id]    Script Date: 21/11/2026 01:38:05 م ******/
CREATE NONCLUSTERED INDEX [IX_goods_receipts_branch_id_salon_id] ON [dbo].[goods_receipts]
(
	[branch_id] ASC,
	[salon_id] ASC
)WITH (PAD_INDEX = OFF, STATISTICS_NORECOMPUTE = OFF, SORT_IN_TEMPDB = OFF, DROP_EXISTING = OFF, ONLINE = OFF, ALLOW_ROW_LOCKS = ON, ALLOW_PAGE_LOCKS = ON, OPTIMIZE_FOR_SEQUENTIAL_KEY = OFF) ON [PRIMARY]
GO
/****** Object:  Index [IX_goods_receipts_posted_stock_transaction_id_salon_id_branch_id]    Script Date: 21/11/2026 01:38:05 م ******/
CREATE NONCLUSTERED INDEX [IX_goods_receipts_posted_stock_transaction_id_salon_id_branch_id] ON [dbo].[goods_receipts]
(
	[posted_stock_transaction_id] ASC,
	[salon_id] ASC,
	[branch_id] ASC
)WITH (PAD_INDEX = OFF, STATISTICS_NORECOMPUTE = OFF, SORT_IN_TEMPDB = OFF, DROP_EXISTING = OFF, ONLINE = OFF, ALLOW_ROW_LOCKS = ON, ALLOW_PAGE_LOCKS = ON, OPTIMIZE_FOR_SEQUENTIAL_KEY = OFF) ON [PRIMARY]
GO
/****** Object:  Index [IX_goods_receipts_purchase_order_id_salon_id_branch_id_supplier_id]    Script Date: 21/11/2026 01:38:05 م ******/
CREATE NONCLUSTERED INDEX [IX_goods_receipts_purchase_order_id_salon_id_branch_id_supplier_id] ON [dbo].[goods_receipts]
(
	[purchase_order_id] ASC,
	[salon_id] ASC,
	[branch_id] ASC,
	[supplier_id] ASC
)WITH (PAD_INDEX = OFF, STATISTICS_NORECOMPUTE = OFF, SORT_IN_TEMPDB = OFF, DROP_EXISTING = OFF, ONLINE = OFF, ALLOW_ROW_LOCKS = ON, ALLOW_PAGE_LOCKS = ON, OPTIMIZE_FOR_SEQUENTIAL_KEY = OFF) ON [PRIMARY]
GO
/****** Object:  Index [IX_goods_receipts_reversal_stock_transaction_id_salon_id_branch_id]    Script Date: 21/11/2026 01:38:05 م ******/
CREATE NONCLUSTERED INDEX [IX_goods_receipts_reversal_stock_transaction_id_salon_id_branch_id] ON [dbo].[goods_receipts]
(
	[reversal_stock_transaction_id] ASC,
	[salon_id] ASC,
	[branch_id] ASC
)WITH (PAD_INDEX = OFF, STATISTICS_NORECOMPUTE = OFF, SORT_IN_TEMPDB = OFF, DROP_EXISTING = OFF, ONLINE = OFF, ALLOW_ROW_LOCKS = ON, ALLOW_PAGE_LOCKS = ON, OPTIMIZE_FOR_SEQUENTIAL_KEY = OFF) ON [PRIMARY]
GO
SET ANSI_PADDING ON
GO
/****** Object:  Index [IX_goods_receipts_salon_id_branch_id_local_receipt_date_status]    Script Date: 21/11/2026 01:38:05 م ******/
CREATE NONCLUSTERED INDEX [IX_goods_receipts_salon_id_branch_id_local_receipt_date_status] ON [dbo].[goods_receipts]
(
	[salon_id] ASC,
	[branch_id] ASC,
	[local_receipt_date] ASC,
	[status] ASC
)WITH (PAD_INDEX = OFF, STATISTICS_NORECOMPUTE = OFF, SORT_IN_TEMPDB = OFF, DROP_EXISTING = OFF, ONLINE = OFF, ALLOW_ROW_LOCKS = ON, ALLOW_PAGE_LOCKS = ON, OPTIMIZE_FOR_SEQUENTIAL_KEY = OFF) ON [PRIMARY]
GO
SET ANSI_PADDING ON
GO
/****** Object:  Index [IX_goods_receipts_salon_id_idempotency_key]    Script Date: 21/11/2026 01:38:05 م ******/
CREATE UNIQUE NONCLUSTERED INDEX [IX_goods_receipts_salon_id_idempotency_key] ON [dbo].[goods_receipts]
(
	[salon_id] ASC,
	[idempotency_key] ASC
)
WHERE ([idempotency_key] IS NOT NULL)
WITH (PAD_INDEX = OFF, STATISTICS_NORECOMPUTE = OFF, SORT_IN_TEMPDB = OFF, IGNORE_DUP_KEY = OFF, DROP_EXISTING = OFF, ONLINE = OFF, ALLOW_ROW_LOCKS = ON, ALLOW_PAGE_LOCKS = ON, OPTIMIZE_FOR_SEQUENTIAL_KEY = OFF) ON [PRIMARY]
GO
SET ANSI_PADDING ON
GO
/****** Object:  Index [IX_goods_receipts_salon_id_purchase_order_id_status]    Script Date: 21/11/2026 01:38:05 م ******/
CREATE NONCLUSTERED INDEX [IX_goods_receipts_salon_id_purchase_order_id_status] ON [dbo].[goods_receipts]
(
	[salon_id] ASC,
	[purchase_order_id] ASC,
	[status] ASC
)WITH (PAD_INDEX = OFF, STATISTICS_NORECOMPUTE = OFF, SORT_IN_TEMPDB = OFF, DROP_EXISTING = OFF, ONLINE = OFF, ALLOW_ROW_LOCKS = ON, ALLOW_PAGE_LOCKS = ON, OPTIMIZE_FOR_SEQUENTIAL_KEY = OFF) ON [PRIMARY]
GO
SET ANSI_PADDING ON
GO
/****** Object:  Index [IX_goods_receipts_salon_id_receipt_number]    Script Date: 21/11/2026 01:38:05 م ******/
CREATE UNIQUE NONCLUSTERED INDEX [IX_goods_receipts_salon_id_receipt_number] ON [dbo].[goods_receipts]
(
	[salon_id] ASC,
	[receipt_number] ASC
)
WHERE ([receipt_number] IS NOT NULL)
WITH (PAD_INDEX = OFF, STATISTICS_NORECOMPUTE = OFF, SORT_IN_TEMPDB = OFF, IGNORE_DUP_KEY = OFF, DROP_EXISTING = OFF, ONLINE = OFF, ALLOW_ROW_LOCKS = ON, ALLOW_PAGE_LOCKS = ON, OPTIMIZE_FOR_SEQUENTIAL_KEY = OFF) ON [PRIMARY]
GO
SET ANSI_PADDING ON
GO
/****** Object:  Index [IX_goods_receipts_salon_id_supplier_id_supplier_invoice_number]    Script Date: 21/11/2026 01:38:05 م ******/
CREATE UNIQUE NONCLUSTERED INDEX [IX_goods_receipts_salon_id_supplier_id_supplier_invoice_number] ON [dbo].[goods_receipts]
(
	[salon_id] ASC,
	[supplier_id] ASC,
	[supplier_invoice_number] ASC
)
WHERE ([supplier_invoice_number] IS NOT NULL)
WITH (PAD_INDEX = OFF, STATISTICS_NORECOMPUTE = OFF, SORT_IN_TEMPDB = OFF, IGNORE_DUP_KEY = OFF, DROP_EXISTING = OFF, ONLINE = OFF, ALLOW_ROW_LOCKS = ON, ALLOW_PAGE_LOCKS = ON, OPTIMIZE_FOR_SEQUENTIAL_KEY = OFF) ON [PRIMARY]
GO
/****** Object:  Index [IX_goods_receipts_supplier_id_salon_id]    Script Date: 21/11/2026 01:38:05 م ******/
CREATE NONCLUSTERED INDEX [IX_goods_receipts_supplier_id_salon_id] ON [dbo].[goods_receipts]
(
	[supplier_id] ASC,
	[salon_id] ASC
)WITH (PAD_INDEX = OFF, STATISTICS_NORECOMPUTE = OFF, SORT_IN_TEMPDB = OFF, DROP_EXISTING = OFF, ONLINE = OFF, ALLOW_ROW_LOCKS = ON, ALLOW_PAGE_LOCKS = ON, OPTIMIZE_FOR_SEQUENTIAL_KEY = OFF) ON [PRIMARY]
GO
/****** Object:  Index [IX_idempotency_records_expires_at_utc]    Script Date: 21/11/2026 01:38:05 م ******/
CREATE NONCLUSTERED INDEX [IX_idempotency_records_expires_at_utc] ON [dbo].[idempotency_records]
(
	[expires_at_utc] ASC
)WITH (PAD_INDEX = OFF, STATISTICS_NORECOMPUTE = OFF, SORT_IN_TEMPDB = OFF, DROP_EXISTING = OFF, ONLINE = OFF, ALLOW_ROW_LOCKS = ON, ALLOW_PAGE_LOCKS = ON, OPTIMIZE_FOR_SEQUENTIAL_KEY = OFF) ON [PRIMARY]
GO
SET ANSI_PADDING ON
GO
/****** Object:  Index [IX_idempotency_records_scope_idempotency_key]    Script Date: 21/11/2026 01:38:05 م ******/
CREATE UNIQUE NONCLUSTERED INDEX [IX_idempotency_records_scope_idempotency_key] ON [dbo].[idempotency_records]
(
	[scope] ASC,
	[idempotency_key] ASC
)WITH (PAD_INDEX = OFF, STATISTICS_NORECOMPUTE = OFF, SORT_IN_TEMPDB = OFF, IGNORE_DUP_KEY = OFF, DROP_EXISTING = OFF, ONLINE = OFF, ALLOW_ROW_LOCKS = ON, ALLOW_PAGE_LOCKS = ON, OPTIMIZE_FOR_SEQUENTIAL_KEY = OFF) ON [PRIMARY]
GO
/****** Object:  Index [IX_inventory_transfer_lines_inventory_transfer_id_salon_id]    Script Date: 21/11/2026 01:38:05 م ******/
CREATE NONCLUSTERED INDEX [IX_inventory_transfer_lines_inventory_transfer_id_salon_id] ON [dbo].[inventory_transfer_lines]
(
	[inventory_transfer_id] ASC,
	[salon_id] ASC
)WITH (PAD_INDEX = OFF, STATISTICS_NORECOMPUTE = OFF, SORT_IN_TEMPDB = OFF, DROP_EXISTING = OFF, ONLINE = OFF, ALLOW_ROW_LOCKS = ON, ALLOW_PAGE_LOCKS = ON, OPTIMIZE_FOR_SEQUENTIAL_KEY = OFF) ON [PRIMARY]
GO
/****** Object:  Index [IX_inventory_transfer_lines_product_id_salon_id]    Script Date: 21/11/2026 01:38:05 م ******/
CREATE NONCLUSTERED INDEX [IX_inventory_transfer_lines_product_id_salon_id] ON [dbo].[inventory_transfer_lines]
(
	[product_id] ASC,
	[salon_id] ASC
)WITH (PAD_INDEX = OFF, STATISTICS_NORECOMPUTE = OFF, SORT_IN_TEMPDB = OFF, DROP_EXISTING = OFF, ONLINE = OFF, ALLOW_ROW_LOCKS = ON, ALLOW_PAGE_LOCKS = ON, OPTIMIZE_FOR_SEQUENTIAL_KEY = OFF) ON [PRIMARY]
GO
/****** Object:  Index [IX_inventory_transfer_lines_salon_id_inventory_transfer_id_display_order]    Script Date: 21/11/2026 01:38:05 م ******/
CREATE UNIQUE NONCLUSTERED INDEX [IX_inventory_transfer_lines_salon_id_inventory_transfer_id_display_order] ON [dbo].[inventory_transfer_lines]
(
	[salon_id] ASC,
	[inventory_transfer_id] ASC,
	[display_order] ASC
)WITH (PAD_INDEX = OFF, STATISTICS_NORECOMPUTE = OFF, SORT_IN_TEMPDB = OFF, IGNORE_DUP_KEY = OFF, DROP_EXISTING = OFF, ONLINE = OFF, ALLOW_ROW_LOCKS = ON, ALLOW_PAGE_LOCKS = ON, OPTIMIZE_FOR_SEQUENTIAL_KEY = OFF) ON [PRIMARY]
GO
/****** Object:  Index [IX_inventory_transfer_lines_salon_id_inventory_transfer_id_product_id]    Script Date: 21/11/2026 01:38:05 م ******/
CREATE UNIQUE NONCLUSTERED INDEX [IX_inventory_transfer_lines_salon_id_inventory_transfer_id_product_id] ON [dbo].[inventory_transfer_lines]
(
	[salon_id] ASC,
	[inventory_transfer_id] ASC,
	[product_id] ASC
)WITH (PAD_INDEX = OFF, STATISTICS_NORECOMPUTE = OFF, SORT_IN_TEMPDB = OFF, IGNORE_DUP_KEY = OFF, DROP_EXISTING = OFF, ONLINE = OFF, ALLOW_ROW_LOCKS = ON, ALLOW_PAGE_LOCKS = ON, OPTIMIZE_FOR_SEQUENTIAL_KEY = OFF) ON [PRIMARY]
GO
/****** Object:  Index [IX_inventory_transfer_status_history_inventory_transfer_id_salon_id]    Script Date: 21/11/2026 01:38:05 م ******/
CREATE NONCLUSTERED INDEX [IX_inventory_transfer_status_history_inventory_transfer_id_salon_id] ON [dbo].[inventory_transfer_status_history]
(
	[inventory_transfer_id] ASC,
	[salon_id] ASC
)WITH (PAD_INDEX = OFF, STATISTICS_NORECOMPUTE = OFF, SORT_IN_TEMPDB = OFF, DROP_EXISTING = OFF, ONLINE = OFF, ALLOW_ROW_LOCKS = ON, ALLOW_PAGE_LOCKS = ON, OPTIMIZE_FOR_SEQUENTIAL_KEY = OFF) ON [PRIMARY]
GO
/****** Object:  Index [IX_inventory_transfer_status_history_salon_id_inventory_transfer_id_changed_at_utc]    Script Date: 21/11/2026 01:38:05 م ******/
CREATE NONCLUSTERED INDEX [IX_inventory_transfer_status_history_salon_id_inventory_transfer_id_changed_at_utc] ON [dbo].[inventory_transfer_status_history]
(
	[salon_id] ASC,
	[inventory_transfer_id] ASC,
	[changed_at_utc] ASC
)WITH (PAD_INDEX = OFF, STATISTICS_NORECOMPUTE = OFF, SORT_IN_TEMPDB = OFF, DROP_EXISTING = OFF, ONLINE = OFF, ALLOW_ROW_LOCKS = ON, ALLOW_PAGE_LOCKS = ON, OPTIMIZE_FOR_SEQUENTIAL_KEY = OFF) ON [PRIMARY]
GO
/****** Object:  Index [IX_inventory_transfers_destination_branch_id_salon_id]    Script Date: 21/11/2026 01:38:05 م ******/
CREATE NONCLUSTERED INDEX [IX_inventory_transfers_destination_branch_id_salon_id] ON [dbo].[inventory_transfers]
(
	[destination_branch_id] ASC,
	[salon_id] ASC
)WITH (PAD_INDEX = OFF, STATISTICS_NORECOMPUTE = OFF, SORT_IN_TEMPDB = OFF, DROP_EXISTING = OFF, ONLINE = OFF, ALLOW_ROW_LOCKS = ON, ALLOW_PAGE_LOCKS = ON, OPTIMIZE_FOR_SEQUENTIAL_KEY = OFF) ON [PRIMARY]
GO
/****** Object:  Index [IX_inventory_transfers_inbound_stock_transaction_id_salon_id_destination_branch_id]    Script Date: 21/11/2026 01:38:05 م ******/
CREATE NONCLUSTERED INDEX [IX_inventory_transfers_inbound_stock_transaction_id_salon_id_destination_branch_id] ON [dbo].[inventory_transfers]
(
	[inbound_stock_transaction_id] ASC,
	[salon_id] ASC,
	[destination_branch_id] ASC
)WITH (PAD_INDEX = OFF, STATISTICS_NORECOMPUTE = OFF, SORT_IN_TEMPDB = OFF, DROP_EXISTING = OFF, ONLINE = OFF, ALLOW_ROW_LOCKS = ON, ALLOW_PAGE_LOCKS = ON, OPTIMIZE_FOR_SEQUENTIAL_KEY = OFF) ON [PRIMARY]
GO
/****** Object:  Index [IX_inventory_transfers_outbound_stock_transaction_id_salon_id_source_branch_id]    Script Date: 21/11/2026 01:38:05 م ******/
CREATE NONCLUSTERED INDEX [IX_inventory_transfers_outbound_stock_transaction_id_salon_id_source_branch_id] ON [dbo].[inventory_transfers]
(
	[outbound_stock_transaction_id] ASC,
	[salon_id] ASC,
	[source_branch_id] ASC
)WITH (PAD_INDEX = OFF, STATISTICS_NORECOMPUTE = OFF, SORT_IN_TEMPDB = OFF, DROP_EXISTING = OFF, ONLINE = OFF, ALLOW_ROW_LOCKS = ON, ALLOW_PAGE_LOCKS = ON, OPTIMIZE_FOR_SEQUENTIAL_KEY = OFF) ON [PRIMARY]
GO
SET ANSI_PADDING ON
GO
/****** Object:  Index [IX_inventory_transfers_salon_id_destination_branch_id_local_transfer_date_status]    Script Date: 21/11/2026 01:38:05 م ******/
CREATE NONCLUSTERED INDEX [IX_inventory_transfers_salon_id_destination_branch_id_local_transfer_date_status] ON [dbo].[inventory_transfers]
(
	[salon_id] ASC,
	[destination_branch_id] ASC,
	[local_transfer_date] ASC,
	[status] ASC
)WITH (PAD_INDEX = OFF, STATISTICS_NORECOMPUTE = OFF, SORT_IN_TEMPDB = OFF, DROP_EXISTING = OFF, ONLINE = OFF, ALLOW_ROW_LOCKS = ON, ALLOW_PAGE_LOCKS = ON, OPTIMIZE_FOR_SEQUENTIAL_KEY = OFF) ON [PRIMARY]
GO
SET ANSI_PADDING ON
GO
/****** Object:  Index [IX_inventory_transfers_salon_id_idempotency_key]    Script Date: 21/11/2026 01:38:05 م ******/
CREATE UNIQUE NONCLUSTERED INDEX [IX_inventory_transfers_salon_id_idempotency_key] ON [dbo].[inventory_transfers]
(
	[salon_id] ASC,
	[idempotency_key] ASC
)
WHERE ([idempotency_key] IS NOT NULL)
WITH (PAD_INDEX = OFF, STATISTICS_NORECOMPUTE = OFF, SORT_IN_TEMPDB = OFF, IGNORE_DUP_KEY = OFF, DROP_EXISTING = OFF, ONLINE = OFF, ALLOW_ROW_LOCKS = ON, ALLOW_PAGE_LOCKS = ON, OPTIMIZE_FOR_SEQUENTIAL_KEY = OFF) ON [PRIMARY]
GO
SET ANSI_PADDING ON
GO
/****** Object:  Index [IX_inventory_transfers_salon_id_source_branch_id_local_transfer_date_status]    Script Date: 21/11/2026 01:38:05 م ******/
CREATE NONCLUSTERED INDEX [IX_inventory_transfers_salon_id_source_branch_id_local_transfer_date_status] ON [dbo].[inventory_transfers]
(
	[salon_id] ASC,
	[source_branch_id] ASC,
	[local_transfer_date] ASC,
	[status] ASC
)WITH (PAD_INDEX = OFF, STATISTICS_NORECOMPUTE = OFF, SORT_IN_TEMPDB = OFF, DROP_EXISTING = OFF, ONLINE = OFF, ALLOW_ROW_LOCKS = ON, ALLOW_PAGE_LOCKS = ON, OPTIMIZE_FOR_SEQUENTIAL_KEY = OFF) ON [PRIMARY]
GO
SET ANSI_PADDING ON
GO
/****** Object:  Index [IX_inventory_transfers_salon_id_transfer_number]    Script Date: 21/11/2026 01:38:05 م ******/
CREATE UNIQUE NONCLUSTERED INDEX [IX_inventory_transfers_salon_id_transfer_number] ON [dbo].[inventory_transfers]
(
	[salon_id] ASC,
	[transfer_number] ASC
)
WHERE ([transfer_number] IS NOT NULL)
WITH (PAD_INDEX = OFF, STATISTICS_NORECOMPUTE = OFF, SORT_IN_TEMPDB = OFF, IGNORE_DUP_KEY = OFF, DROP_EXISTING = OFF, ONLINE = OFF, ALLOW_ROW_LOCKS = ON, ALLOW_PAGE_LOCKS = ON, OPTIMIZE_FOR_SEQUENTIAL_KEY = OFF) ON [PRIMARY]
GO
/****** Object:  Index [IX_inventory_transfers_source_branch_id_salon_id]    Script Date: 21/11/2026 01:38:05 م ******/
CREATE NONCLUSTERED INDEX [IX_inventory_transfers_source_branch_id_salon_id] ON [dbo].[inventory_transfers]
(
	[source_branch_id] ASC,
	[salon_id] ASC
)WITH (PAD_INDEX = OFF, STATISTICS_NORECOMPUTE = OFF, SORT_IN_TEMPDB = OFF, DROP_EXISTING = OFF, ONLINE = OFF, ALLOW_ROW_LOCKS = ON, ALLOW_PAGE_LOCKS = ON, OPTIMIZE_FOR_SEQUENTIAL_KEY = OFF) ON [PRIMARY]
GO
/****** Object:  Index [IX_invoice_adjustment_allocations_invoice_adjustment_id_salon_id_invoice_id]    Script Date: 21/11/2026 01:38:05 م ******/
CREATE NONCLUSTERED INDEX [IX_invoice_adjustment_allocations_invoice_adjustment_id_salon_id_invoice_id] ON [dbo].[invoice_adjustment_allocations]
(
	[invoice_adjustment_id] ASC,
	[salon_id] ASC,
	[invoice_id] ASC
)WITH (PAD_INDEX = OFF, STATISTICS_NORECOMPUTE = OFF, SORT_IN_TEMPDB = OFF, DROP_EXISTING = OFF, ONLINE = OFF, ALLOW_ROW_LOCKS = ON, ALLOW_PAGE_LOCKS = ON, OPTIMIZE_FOR_SEQUENTIAL_KEY = OFF) ON [PRIMARY]
GO
/****** Object:  Index [IX_invoice_adjustment_allocations_invoice_line_id_salon_id_invoice_id]    Script Date: 21/11/2026 01:38:05 م ******/
CREATE NONCLUSTERED INDEX [IX_invoice_adjustment_allocations_invoice_line_id_salon_id_invoice_id] ON [dbo].[invoice_adjustment_allocations]
(
	[invoice_line_id] ASC,
	[salon_id] ASC,
	[invoice_id] ASC
)WITH (PAD_INDEX = OFF, STATISTICS_NORECOMPUTE = OFF, SORT_IN_TEMPDB = OFF, DROP_EXISTING = OFF, ONLINE = OFF, ALLOW_ROW_LOCKS = ON, ALLOW_PAGE_LOCKS = ON, OPTIMIZE_FOR_SEQUENTIAL_KEY = OFF) ON [PRIMARY]
GO
/****** Object:  Index [IX_invoice_adjustment_allocations_salon_id_invoice_adjustment_id_invoice_line_id]    Script Date: 21/11/2026 01:38:05 م ******/
CREATE UNIQUE NONCLUSTERED INDEX [IX_invoice_adjustment_allocations_salon_id_invoice_adjustment_id_invoice_line_id] ON [dbo].[invoice_adjustment_allocations]
(
	[salon_id] ASC,
	[invoice_adjustment_id] ASC,
	[invoice_line_id] ASC
)WITH (PAD_INDEX = OFF, STATISTICS_NORECOMPUTE = OFF, SORT_IN_TEMPDB = OFF, IGNORE_DUP_KEY = OFF, DROP_EXISTING = OFF, ONLINE = OFF, ALLOW_ROW_LOCKS = ON, ALLOW_PAGE_LOCKS = ON, OPTIMIZE_FOR_SEQUENTIAL_KEY = OFF) ON [PRIMARY]
GO
/****** Object:  Index [IX_invoice_adjustment_allocations_salon_id_invoice_id_display_order]    Script Date: 21/11/2026 01:38:05 م ******/
CREATE NONCLUSTERED INDEX [IX_invoice_adjustment_allocations_salon_id_invoice_id_display_order] ON [dbo].[invoice_adjustment_allocations]
(
	[salon_id] ASC,
	[invoice_id] ASC,
	[display_order] ASC
)WITH (PAD_INDEX = OFF, STATISTICS_NORECOMPUTE = OFF, SORT_IN_TEMPDB = OFF, DROP_EXISTING = OFF, ONLINE = OFF, ALLOW_ROW_LOCKS = ON, ALLOW_PAGE_LOCKS = ON, OPTIMIZE_FOR_SEQUENTIAL_KEY = OFF) ON [PRIMARY]
GO
/****** Object:  Index [IX_invoice_adjustments_invoice_id_salon_id]    Script Date: 21/11/2026 01:38:05 م ******/
CREATE NONCLUSTERED INDEX [IX_invoice_adjustments_invoice_id_salon_id] ON [dbo].[invoice_adjustments]
(
	[invoice_id] ASC,
	[salon_id] ASC
)WITH (PAD_INDEX = OFF, STATISTICS_NORECOMPUTE = OFF, SORT_IN_TEMPDB = OFF, DROP_EXISTING = OFF, ONLINE = OFF, ALLOW_ROW_LOCKS = ON, ALLOW_PAGE_LOCKS = ON, OPTIMIZE_FOR_SEQUENTIAL_KEY = OFF) ON [PRIMARY]
GO
/****** Object:  Index [IX_invoice_adjustments_invoice_line_id_salon_id_invoice_id]    Script Date: 21/11/2026 01:38:05 م ******/
CREATE NONCLUSTERED INDEX [IX_invoice_adjustments_invoice_line_id_salon_id_invoice_id] ON [dbo].[invoice_adjustments]
(
	[invoice_line_id] ASC,
	[salon_id] ASC,
	[invoice_id] ASC
)WITH (PAD_INDEX = OFF, STATISTICS_NORECOMPUTE = OFF, SORT_IN_TEMPDB = OFF, DROP_EXISTING = OFF, ONLINE = OFF, ALLOW_ROW_LOCKS = ON, ALLOW_PAGE_LOCKS = ON, OPTIMIZE_FOR_SEQUENTIAL_KEY = OFF) ON [PRIMARY]
GO
/****** Object:  Index [IX_invoice_adjustments_salon_id_invoice_id_display_order]    Script Date: 21/11/2026 01:38:05 م ******/
CREATE UNIQUE NONCLUSTERED INDEX [IX_invoice_adjustments_salon_id_invoice_id_display_order] ON [dbo].[invoice_adjustments]
(
	[salon_id] ASC,
	[invoice_id] ASC,
	[display_order] ASC
)WITH (PAD_INDEX = OFF, STATISTICS_NORECOMPUTE = OFF, SORT_IN_TEMPDB = OFF, IGNORE_DUP_KEY = OFF, DROP_EXISTING = OFF, ONLINE = OFF, ALLOW_ROW_LOCKS = ON, ALLOW_PAGE_LOCKS = ON, OPTIMIZE_FOR_SEQUENTIAL_KEY = OFF) ON [PRIMARY]
GO
/****** Object:  Index [IX_invoice_adjustments_salon_id_invoice_line_id]    Script Date: 21/11/2026 01:38:05 م ******/
CREATE NONCLUSTERED INDEX [IX_invoice_adjustments_salon_id_invoice_line_id] ON [dbo].[invoice_adjustments]
(
	[salon_id] ASC,
	[invoice_line_id] ASC
)WITH (PAD_INDEX = OFF, STATISTICS_NORECOMPUTE = OFF, SORT_IN_TEMPDB = OFF, DROP_EXISTING = OFF, ONLINE = OFF, ALLOW_ROW_LOCKS = ON, ALLOW_PAGE_LOCKS = ON, OPTIMIZE_FOR_SEQUENTIAL_KEY = OFF) ON [PRIMARY]
GO
/****** Object:  Index [IX_invoice_adjustments_source_customer_package_id_salon_id]    Script Date: 21/11/2026 01:38:05 م ******/
CREATE NONCLUSTERED INDEX [IX_invoice_adjustments_source_customer_package_id_salon_id] ON [dbo].[invoice_adjustments]
(
	[source_customer_package_id] ASC,
	[salon_id] ASC
)WITH (PAD_INDEX = OFF, STATISTICS_NORECOMPUTE = OFF, SORT_IN_TEMPDB = OFF, DROP_EXISTING = OFF, ONLINE = OFF, ALLOW_ROW_LOCKS = ON, ALLOW_PAGE_LOCKS = ON, OPTIMIZE_FOR_SEQUENTIAL_KEY = OFF) ON [PRIMARY]
GO
/****** Object:  Index [IX_invoice_adjustments_source_loyalty_transaction_id_salon_id]    Script Date: 21/11/2026 01:38:05 م ******/
CREATE NONCLUSTERED INDEX [IX_invoice_adjustments_source_loyalty_transaction_id_salon_id] ON [dbo].[invoice_adjustments]
(
	[source_loyalty_transaction_id] ASC,
	[salon_id] ASC
)WITH (PAD_INDEX = OFF, STATISTICS_NORECOMPUTE = OFF, SORT_IN_TEMPDB = OFF, DROP_EXISTING = OFF, ONLINE = OFF, ALLOW_ROW_LOCKS = ON, ALLOW_PAGE_LOCKS = ON, OPTIMIZE_FOR_SEQUENTIAL_KEY = OFF) ON [PRIMARY]
GO
/****** Object:  Index [IX_invoice_adjustments_source_membership_subscription_id_salon_id]    Script Date: 21/11/2026 01:38:05 م ******/
CREATE NONCLUSTERED INDEX [IX_invoice_adjustments_source_membership_subscription_id_salon_id] ON [dbo].[invoice_adjustments]
(
	[source_membership_subscription_id] ASC,
	[salon_id] ASC
)WITH (PAD_INDEX = OFF, STATISTICS_NORECOMPUTE = OFF, SORT_IN_TEMPDB = OFF, DROP_EXISTING = OFF, ONLINE = OFF, ALLOW_ROW_LOCKS = ON, ALLOW_PAGE_LOCKS = ON, OPTIMIZE_FOR_SEQUENTIAL_KEY = OFF) ON [PRIMARY]
GO
/****** Object:  Index [IX_invoice_line_employees_employee_id_salon_id]    Script Date: 21/11/2026 01:38:05 م ******/
CREATE NONCLUSTERED INDEX [IX_invoice_line_employees_employee_id_salon_id] ON [dbo].[invoice_line_employees]
(
	[employee_id] ASC,
	[salon_id] ASC
)WITH (PAD_INDEX = OFF, STATISTICS_NORECOMPUTE = OFF, SORT_IN_TEMPDB = OFF, DROP_EXISTING = OFF, ONLINE = OFF, ALLOW_ROW_LOCKS = ON, ALLOW_PAGE_LOCKS = ON, OPTIMIZE_FOR_SEQUENTIAL_KEY = OFF) ON [PRIMARY]
GO
/****** Object:  Index [IX_invoice_line_employees_invoice_line_id_is_primary]    Script Date: 21/11/2026 01:38:05 م ******/
CREATE UNIQUE NONCLUSTERED INDEX [IX_invoice_line_employees_invoice_line_id_is_primary] ON [dbo].[invoice_line_employees]
(
	[invoice_line_id] ASC,
	[is_primary] ASC
)
WHERE ([is_primary]=(1))
WITH (PAD_INDEX = OFF, STATISTICS_NORECOMPUTE = OFF, SORT_IN_TEMPDB = OFF, IGNORE_DUP_KEY = OFF, DROP_EXISTING = OFF, ONLINE = OFF, ALLOW_ROW_LOCKS = ON, ALLOW_PAGE_LOCKS = ON, OPTIMIZE_FOR_SEQUENTIAL_KEY = OFF) ON [PRIMARY]
GO
/****** Object:  Index [IX_invoice_line_employees_invoice_line_id_salon_id_invoice_id]    Script Date: 21/11/2026 01:38:05 م ******/
CREATE NONCLUSTERED INDEX [IX_invoice_line_employees_invoice_line_id_salon_id_invoice_id] ON [dbo].[invoice_line_employees]
(
	[invoice_line_id] ASC,
	[salon_id] ASC,
	[invoice_id] ASC
)WITH (PAD_INDEX = OFF, STATISTICS_NORECOMPUTE = OFF, SORT_IN_TEMPDB = OFF, DROP_EXISTING = OFF, ONLINE = OFF, ALLOW_ROW_LOCKS = ON, ALLOW_PAGE_LOCKS = ON, OPTIMIZE_FOR_SEQUENTIAL_KEY = OFF) ON [PRIMARY]
GO
/****** Object:  Index [IX_invoice_line_employees_salon_id_invoice_line_id_employee_id]    Script Date: 21/11/2026 01:38:05 م ******/
CREATE UNIQUE NONCLUSTERED INDEX [IX_invoice_line_employees_salon_id_invoice_line_id_employee_id] ON [dbo].[invoice_line_employees]
(
	[salon_id] ASC,
	[invoice_line_id] ASC,
	[employee_id] ASC
)WITH (PAD_INDEX = OFF, STATISTICS_NORECOMPUTE = OFF, SORT_IN_TEMPDB = OFF, IGNORE_DUP_KEY = OFF, DROP_EXISTING = OFF, ONLINE = OFF, ALLOW_ROW_LOCKS = ON, ALLOW_PAGE_LOCKS = ON, OPTIMIZE_FOR_SEQUENTIAL_KEY = OFF) ON [PRIMARY]
GO
/****** Object:  Index [IX_invoice_line_tax_components_invoice_line_id_salon_id_invoice_id]    Script Date: 21/11/2026 01:38:05 م ******/
CREATE NONCLUSTERED INDEX [IX_invoice_line_tax_components_invoice_line_id_salon_id_invoice_id] ON [dbo].[invoice_line_tax_components]
(
	[invoice_line_id] ASC,
	[salon_id] ASC,
	[invoice_id] ASC
)WITH (PAD_INDEX = OFF, STATISTICS_NORECOMPUTE = OFF, SORT_IN_TEMPDB = OFF, DROP_EXISTING = OFF, ONLINE = OFF, ALLOW_ROW_LOCKS = ON, ALLOW_PAGE_LOCKS = ON, OPTIMIZE_FOR_SEQUENTIAL_KEY = OFF) ON [PRIMARY]
GO
/****** Object:  Index [IX_invoice_line_tax_components_salon_id_invoice_id_display_order]    Script Date: 21/11/2026 01:38:05 م ******/
CREATE NONCLUSTERED INDEX [IX_invoice_line_tax_components_salon_id_invoice_id_display_order] ON [dbo].[invoice_line_tax_components]
(
	[salon_id] ASC,
	[invoice_id] ASC,
	[display_order] ASC
)WITH (PAD_INDEX = OFF, STATISTICS_NORECOMPUTE = OFF, SORT_IN_TEMPDB = OFF, DROP_EXISTING = OFF, ONLINE = OFF, ALLOW_ROW_LOCKS = ON, ALLOW_PAGE_LOCKS = ON, OPTIMIZE_FOR_SEQUENTIAL_KEY = OFF) ON [PRIMARY]
GO
SET ANSI_PADDING ON
GO
/****** Object:  Index [IX_invoice_line_tax_components_salon_id_invoice_line_id_component_code_snapshot]    Script Date: 21/11/2026 01:38:05 م ******/
CREATE UNIQUE NONCLUSTERED INDEX [IX_invoice_line_tax_components_salon_id_invoice_line_id_component_code_snapshot] ON [dbo].[invoice_line_tax_components]
(
	[salon_id] ASC,
	[invoice_line_id] ASC,
	[component_code_snapshot] ASC
)WITH (PAD_INDEX = OFF, STATISTICS_NORECOMPUTE = OFF, SORT_IN_TEMPDB = OFF, IGNORE_DUP_KEY = OFF, DROP_EXISTING = OFF, ONLINE = OFF, ALLOW_ROW_LOCKS = ON, ALLOW_PAGE_LOCKS = ON, OPTIMIZE_FOR_SEQUENTIAL_KEY = OFF) ON [PRIMARY]
GO
/****** Object:  Index [IX_invoice_line_tax_components_source_tax_component_id_source_tax_scheme_id]    Script Date: 21/11/2026 01:38:05 م ******/
CREATE NONCLUSTERED INDEX [IX_invoice_line_tax_components_source_tax_component_id_source_tax_scheme_id] ON [dbo].[invoice_line_tax_components]
(
	[source_tax_component_id] ASC,
	[source_tax_scheme_id] ASC
)WITH (PAD_INDEX = OFF, STATISTICS_NORECOMPUTE = OFF, SORT_IN_TEMPDB = OFF, DROP_EXISTING = OFF, ONLINE = OFF, ALLOW_ROW_LOCKS = ON, ALLOW_PAGE_LOCKS = ON, OPTIMIZE_FOR_SEQUENTIAL_KEY = OFF) ON [PRIMARY]
GO
/****** Object:  Index [IX_invoice_line_tax_components_source_tax_scheme_id_salon_id]    Script Date: 21/11/2026 01:38:05 م ******/
CREATE NONCLUSTERED INDEX [IX_invoice_line_tax_components_source_tax_scheme_id_salon_id] ON [dbo].[invoice_line_tax_components]
(
	[source_tax_scheme_id] ASC,
	[salon_id] ASC
)WITH (PAD_INDEX = OFF, STATISTICS_NORECOMPUTE = OFF, SORT_IN_TEMPDB = OFF, DROP_EXISTING = OFF, ONLINE = OFF, ALLOW_ROW_LOCKS = ON, ALLOW_PAGE_LOCKS = ON, OPTIMIZE_FOR_SEQUENTIAL_KEY = OFF) ON [PRIMARY]
GO
/****** Object:  Index [IX_invoice_lines_appointment_service_id_salon_id]    Script Date: 21/11/2026 01:38:05 م ******/
CREATE NONCLUSTERED INDEX [IX_invoice_lines_appointment_service_id_salon_id] ON [dbo].[invoice_lines]
(
	[appointment_service_id] ASC,
	[salon_id] ASC
)WITH (PAD_INDEX = OFF, STATISTICS_NORECOMPUTE = OFF, SORT_IN_TEMPDB = OFF, DROP_EXISTING = OFF, ONLINE = OFF, ALLOW_ROW_LOCKS = ON, ALLOW_PAGE_LOCKS = ON, OPTIMIZE_FOR_SEQUENTIAL_KEY = OFF) ON [PRIMARY]
GO
/****** Object:  Index [IX_invoice_lines_invoice_id_salon_id]    Script Date: 21/11/2026 01:38:05 م ******/
CREATE NONCLUSTERED INDEX [IX_invoice_lines_invoice_id_salon_id] ON [dbo].[invoice_lines]
(
	[invoice_id] ASC,
	[salon_id] ASC
)WITH (PAD_INDEX = OFF, STATISTICS_NORECOMPUTE = OFF, SORT_IN_TEMPDB = OFF, DROP_EXISTING = OFF, ONLINE = OFF, ALLOW_ROW_LOCKS = ON, ALLOW_PAGE_LOCKS = ON, OPTIMIZE_FOR_SEQUENTIAL_KEY = OFF) ON [PRIMARY]
GO
/****** Object:  Index [IX_invoice_lines_membership_plan_id_salon_id]    Script Date: 21/11/2026 01:38:05 م ******/
CREATE NONCLUSTERED INDEX [IX_invoice_lines_membership_plan_id_salon_id] ON [dbo].[invoice_lines]
(
	[membership_plan_id] ASC,
	[salon_id] ASC
)WITH (PAD_INDEX = OFF, STATISTICS_NORECOMPUTE = OFF, SORT_IN_TEMPDB = OFF, DROP_EXISTING = OFF, ONLINE = OFF, ALLOW_ROW_LOCKS = ON, ALLOW_PAGE_LOCKS = ON, OPTIMIZE_FOR_SEQUENTIAL_KEY = OFF) ON [PRIMARY]
GO
/****** Object:  Index [IX_invoice_lines_product_id_salon_id]    Script Date: 21/11/2026 01:38:05 م ******/
CREATE NONCLUSTERED INDEX [IX_invoice_lines_product_id_salon_id] ON [dbo].[invoice_lines]
(
	[product_id] ASC,
	[salon_id] ASC
)WITH (PAD_INDEX = OFF, STATISTICS_NORECOMPUTE = OFF, SORT_IN_TEMPDB = OFF, DROP_EXISTING = OFF, ONLINE = OFF, ALLOW_ROW_LOCKS = ON, ALLOW_PAGE_LOCKS = ON, OPTIMIZE_FOR_SEQUENTIAL_KEY = OFF) ON [PRIMARY]
GO
/****** Object:  Index [IX_invoice_lines_salon_id_appointment_service_id]    Script Date: 21/11/2026 01:38:05 م ******/
CREATE NONCLUSTERED INDEX [IX_invoice_lines_salon_id_appointment_service_id] ON [dbo].[invoice_lines]
(
	[salon_id] ASC,
	[appointment_service_id] ASC
)WITH (PAD_INDEX = OFF, STATISTICS_NORECOMPUTE = OFF, SORT_IN_TEMPDB = OFF, DROP_EXISTING = OFF, ONLINE = OFF, ALLOW_ROW_LOCKS = ON, ALLOW_PAGE_LOCKS = ON, OPTIMIZE_FOR_SEQUENTIAL_KEY = OFF) ON [PRIMARY]
GO
/****** Object:  Index [IX_invoice_lines_salon_id_invoice_id_display_order]    Script Date: 21/11/2026 01:38:05 م ******/
CREATE UNIQUE NONCLUSTERED INDEX [IX_invoice_lines_salon_id_invoice_id_display_order] ON [dbo].[invoice_lines]
(
	[salon_id] ASC,
	[invoice_id] ASC,
	[display_order] ASC
)WITH (PAD_INDEX = OFF, STATISTICS_NORECOMPUTE = OFF, SORT_IN_TEMPDB = OFF, IGNORE_DUP_KEY = OFF, DROP_EXISTING = OFF, ONLINE = OFF, ALLOW_ROW_LOCKS = ON, ALLOW_PAGE_LOCKS = ON, OPTIMIZE_FOR_SEQUENTIAL_KEY = OFF) ON [PRIMARY]
GO
/****** Object:  Index [IX_invoice_lines_salon_id_membership_plan_id]    Script Date: 21/11/2026 01:38:05 م ******/
CREATE NONCLUSTERED INDEX [IX_invoice_lines_salon_id_membership_plan_id] ON [dbo].[invoice_lines]
(
	[salon_id] ASC,
	[membership_plan_id] ASC
)WITH (PAD_INDEX = OFF, STATISTICS_NORECOMPUTE = OFF, SORT_IN_TEMPDB = OFF, DROP_EXISTING = OFF, ONLINE = OFF, ALLOW_ROW_LOCKS = ON, ALLOW_PAGE_LOCKS = ON, OPTIMIZE_FOR_SEQUENTIAL_KEY = OFF) ON [PRIMARY]
GO
/****** Object:  Index [IX_invoice_lines_salon_id_product_id]    Script Date: 21/11/2026 01:38:05 م ******/
CREATE NONCLUSTERED INDEX [IX_invoice_lines_salon_id_product_id] ON [dbo].[invoice_lines]
(
	[salon_id] ASC,
	[product_id] ASC
)WITH (PAD_INDEX = OFF, STATISTICS_NORECOMPUTE = OFF, SORT_IN_TEMPDB = OFF, DROP_EXISTING = OFF, ONLINE = OFF, ALLOW_ROW_LOCKS = ON, ALLOW_PAGE_LOCKS = ON, OPTIMIZE_FOR_SEQUENTIAL_KEY = OFF) ON [PRIMARY]
GO
/****** Object:  Index [IX_invoice_lines_salon_id_service_id]    Script Date: 21/11/2026 01:38:05 م ******/
CREATE NONCLUSTERED INDEX [IX_invoice_lines_salon_id_service_id] ON [dbo].[invoice_lines]
(
	[salon_id] ASC,
	[service_id] ASC
)WITH (PAD_INDEX = OFF, STATISTICS_NORECOMPUTE = OFF, SORT_IN_TEMPDB = OFF, DROP_EXISTING = OFF, ONLINE = OFF, ALLOW_ROW_LOCKS = ON, ALLOW_PAGE_LOCKS = ON, OPTIMIZE_FOR_SEQUENTIAL_KEY = OFF) ON [PRIMARY]
GO
/****** Object:  Index [IX_invoice_lines_salon_id_service_package_id]    Script Date: 21/11/2026 01:38:05 م ******/
CREATE NONCLUSTERED INDEX [IX_invoice_lines_salon_id_service_package_id] ON [dbo].[invoice_lines]
(
	[salon_id] ASC,
	[service_package_id] ASC
)WITH (PAD_INDEX = OFF, STATISTICS_NORECOMPUTE = OFF, SORT_IN_TEMPDB = OFF, DROP_EXISTING = OFF, ONLINE = OFF, ALLOW_ROW_LOCKS = ON, ALLOW_PAGE_LOCKS = ON, OPTIMIZE_FOR_SEQUENTIAL_KEY = OFF) ON [PRIMARY]
GO
/****** Object:  Index [IX_invoice_lines_service_id_salon_id]    Script Date: 21/11/2026 01:38:05 م ******/
CREATE NONCLUSTERED INDEX [IX_invoice_lines_service_id_salon_id] ON [dbo].[invoice_lines]
(
	[service_id] ASC,
	[salon_id] ASC
)WITH (PAD_INDEX = OFF, STATISTICS_NORECOMPUTE = OFF, SORT_IN_TEMPDB = OFF, DROP_EXISTING = OFF, ONLINE = OFF, ALLOW_ROW_LOCKS = ON, ALLOW_PAGE_LOCKS = ON, OPTIMIZE_FOR_SEQUENTIAL_KEY = OFF) ON [PRIMARY]
GO
/****** Object:  Index [IX_invoice_lines_service_package_id_salon_id]    Script Date: 21/11/2026 01:38:05 م ******/
CREATE NONCLUSTERED INDEX [IX_invoice_lines_service_package_id_salon_id] ON [dbo].[invoice_lines]
(
	[service_package_id] ASC,
	[salon_id] ASC
)WITH (PAD_INDEX = OFF, STATISTICS_NORECOMPUTE = OFF, SORT_IN_TEMPDB = OFF, DROP_EXISTING = OFF, ONLINE = OFF, ALLOW_ROW_LOCKS = ON, ALLOW_PAGE_LOCKS = ON, OPTIMIZE_FOR_SEQUENTIAL_KEY = OFF) ON [PRIMARY]
GO
/****** Object:  Index [IX_invoice_lines_temp_branch_id]    Script Date: 21/11/2026 01:38:05 م ******/
CREATE NONCLUSTERED INDEX [IX_invoice_lines_temp_branch_id] ON [dbo].[invoice_lines_temp]
(
	[branch_id] ASC
)WITH (PAD_INDEX = OFF, STATISTICS_NORECOMPUTE = OFF, SORT_IN_TEMPDB = OFF, DROP_EXISTING = OFF, ONLINE = OFF, ALLOW_ROW_LOCKS = ON, ALLOW_PAGE_LOCKS = ON, OPTIMIZE_FOR_SEQUENTIAL_KEY = OFF) ON [PRIMARY]
GO
SET ANSI_PADDING ON
GO
/****** Object:  Index [IX_invoice_lines_temp_scope_line]    Script Date: 21/11/2026 01:38:05 م ******/
CREATE UNIQUE NONCLUSTERED INDEX [IX_invoice_lines_temp_scope_line] ON [dbo].[invoice_lines_temp]
(
	[salon_id] ASC,
	[branch_id] ASC,
	[pos_no] ASC,
	[user_id] ASC,
	[line_key] ASC
)
WHERE ([salon_id] IS NOT NULL AND [branch_id] IS NOT NULL AND [pos_no] IS NOT NULL AND [user_id] IS NOT NULL AND [line_key] IS NOT NULL)
WITH (PAD_INDEX = OFF, STATISTICS_NORECOMPUTE = OFF, SORT_IN_TEMPDB = OFF, IGNORE_DUP_KEY = OFF, DROP_EXISTING = OFF, ONLINE = OFF, ALLOW_ROW_LOCKS = ON, ALLOW_PAGE_LOCKS = ON, OPTIMIZE_FOR_SEQUENTIAL_KEY = OFF) ON [PRIMARY]
GO
/****** Object:  Index [IX_invoice_lines_temp_scope_order]    Script Date: 21/11/2026 01:38:05 م ******/
CREATE UNIQUE NONCLUSTERED INDEX [IX_invoice_lines_temp_scope_order] ON [dbo].[invoice_lines_temp]
(
	[salon_id] ASC,
	[branch_id] ASC,
	[pos_no] ASC,
	[user_id] ASC,
	[display_order] ASC
)
WHERE ([salon_id] IS NOT NULL AND [branch_id] IS NOT NULL AND [pos_no] IS NOT NULL AND [user_id] IS NOT NULL AND [display_order] IS NOT NULL)
WITH (PAD_INDEX = OFF, STATISTICS_NORECOMPUTE = OFF, SORT_IN_TEMPDB = OFF, IGNORE_DUP_KEY = OFF, DROP_EXISTING = OFF, ONLINE = OFF, ALLOW_ROW_LOCKS = ON, ALLOW_PAGE_LOCKS = ON, OPTIMIZE_FOR_SEQUENTIAL_KEY = OFF) ON [PRIMARY]
GO
/****** Object:  Index [IX_invoice_lines_temp_user_id]    Script Date: 21/11/2026 01:38:05 م ******/
CREATE NONCLUSTERED INDEX [IX_invoice_lines_temp_user_id] ON [dbo].[invoice_lines_temp]
(
	[user_id] ASC
)WITH (PAD_INDEX = OFF, STATISTICS_NORECOMPUTE = OFF, SORT_IN_TEMPDB = OFF, DROP_EXISTING = OFF, ONLINE = OFF, ALLOW_ROW_LOCKS = ON, ALLOW_PAGE_LOCKS = ON, OPTIMIZE_FOR_SEQUENTIAL_KEY = OFF) ON [PRIMARY]
GO
/****** Object:  Index [IX_invoice_payment_status_history_invoice_payment_id_salon_id_branch_id_invoice_id]    Script Date: 21/11/2026 01:38:05 م ******/
CREATE NONCLUSTERED INDEX [IX_invoice_payment_status_history_invoice_payment_id_salon_id_branch_id_invoice_id] ON [dbo].[invoice_payment_status_history]
(
	[invoice_payment_id] ASC,
	[salon_id] ASC,
	[branch_id] ASC,
	[invoice_id] ASC
)WITH (PAD_INDEX = OFF, STATISTICS_NORECOMPUTE = OFF, SORT_IN_TEMPDB = OFF, DROP_EXISTING = OFF, ONLINE = OFF, ALLOW_ROW_LOCKS = ON, ALLOW_PAGE_LOCKS = ON, OPTIMIZE_FOR_SEQUENTIAL_KEY = OFF) ON [PRIMARY]
GO
/****** Object:  Index [IX_invoice_payment_status_history_salon_id_invoice_payment_id_changed_at_utc]    Script Date: 21/11/2026 01:38:05 م ******/
CREATE NONCLUSTERED INDEX [IX_invoice_payment_status_history_salon_id_invoice_payment_id_changed_at_utc] ON [dbo].[invoice_payment_status_history]
(
	[salon_id] ASC,
	[invoice_payment_id] ASC,
	[changed_at_utc] ASC
)WITH (PAD_INDEX = OFF, STATISTICS_NORECOMPUTE = OFF, SORT_IN_TEMPDB = OFF, DROP_EXISTING = OFF, ONLINE = OFF, ALLOW_ROW_LOCKS = ON, ALLOW_PAGE_LOCKS = ON, OPTIMIZE_FOR_SEQUENTIAL_KEY = OFF) ON [PRIMARY]
GO
/****** Object:  Index [IX_invoice_payments_invoice_id_salon_id_branch_id]    Script Date: 21/11/2026 01:38:05 م ******/
CREATE NONCLUSTERED INDEX [IX_invoice_payments_invoice_id_salon_id_branch_id] ON [dbo].[invoice_payments]
(
	[invoice_id] ASC,
	[salon_id] ASC,
	[branch_id] ASC
)WITH (PAD_INDEX = OFF, STATISTICS_NORECOMPUTE = OFF, SORT_IN_TEMPDB = OFF, DROP_EXISTING = OFF, ONLINE = OFF, ALLOW_ROW_LOCKS = ON, ALLOW_PAGE_LOCKS = ON, OPTIMIZE_FOR_SEQUENTIAL_KEY = OFF) ON [PRIMARY]
GO
/****** Object:  Index [IX_invoice_payments_parent_payment_id_salon_id_branch_id_invoice_id]    Script Date: 21/11/2026 01:38:05 م ******/
CREATE NONCLUSTERED INDEX [IX_invoice_payments_parent_payment_id_salon_id_branch_id_invoice_id] ON [dbo].[invoice_payments]
(
	[parent_payment_id] ASC,
	[salon_id] ASC,
	[branch_id] ASC,
	[invoice_id] ASC
)WITH (PAD_INDEX = OFF, STATISTICS_NORECOMPUTE = OFF, SORT_IN_TEMPDB = OFF, DROP_EXISTING = OFF, ONLINE = OFF, ALLOW_ROW_LOCKS = ON, ALLOW_PAGE_LOCKS = ON, OPTIMIZE_FOR_SEQUENTIAL_KEY = OFF) ON [PRIMARY]
GO
/****** Object:  Index [IX_invoice_payments_payment_method_id]    Script Date: 21/11/2026 01:38:05 م ******/
CREATE NONCLUSTERED INDEX [IX_invoice_payments_payment_method_id] ON [dbo].[invoice_payments]
(
	[payment_method_id] ASC
)WITH (PAD_INDEX = OFF, STATISTICS_NORECOMPUTE = OFF, SORT_IN_TEMPDB = OFF, DROP_EXISTING = OFF, ONLINE = OFF, ALLOW_ROW_LOCKS = ON, ALLOW_PAGE_LOCKS = ON, OPTIMIZE_FOR_SEQUENTIAL_KEY = OFF) ON [PRIMARY]
GO
/****** Object:  Index [IX_invoice_payments_sales_return_id_salon_id_branch_id_invoice_id]    Script Date: 21/11/2026 01:38:05 م ******/
CREATE NONCLUSTERED INDEX [IX_invoice_payments_sales_return_id_salon_id_branch_id_invoice_id] ON [dbo].[invoice_payments]
(
	[sales_return_id] ASC,
	[salon_id] ASC,
	[branch_id] ASC,
	[invoice_id] ASC
)WITH (PAD_INDEX = OFF, STATISTICS_NORECOMPUTE = OFF, SORT_IN_TEMPDB = OFF, DROP_EXISTING = OFF, ONLINE = OFF, ALLOW_ROW_LOCKS = ON, ALLOW_PAGE_LOCKS = ON, OPTIMIZE_FOR_SEQUENTIAL_KEY = OFF) ON [PRIMARY]
GO
SET ANSI_PADDING ON
GO
/****** Object:  Index [IX_invoice_payments_salon_id_external_reference_direction]    Script Date: 21/11/2026 01:38:05 م ******/
CREATE UNIQUE NONCLUSTERED INDEX [IX_invoice_payments_salon_id_external_reference_direction] ON [dbo].[invoice_payments]
(
	[salon_id] ASC,
	[external_reference] ASC,
	[direction] ASC
)
WHERE ([external_reference] IS NOT NULL)
WITH (PAD_INDEX = OFF, STATISTICS_NORECOMPUTE = OFF, SORT_IN_TEMPDB = OFF, IGNORE_DUP_KEY = OFF, DROP_EXISTING = OFF, ONLINE = OFF, ALLOW_ROW_LOCKS = ON, ALLOW_PAGE_LOCKS = ON, OPTIMIZE_FOR_SEQUENTIAL_KEY = OFF) ON [PRIMARY]
GO
SET ANSI_PADDING ON
GO
/****** Object:  Index [IX_invoice_payments_salon_id_idempotency_key]    Script Date: 21/11/2026 01:38:05 م ******/
CREATE UNIQUE NONCLUSTERED INDEX [IX_invoice_payments_salon_id_idempotency_key] ON [dbo].[invoice_payments]
(
	[salon_id] ASC,
	[idempotency_key] ASC
)WITH (PAD_INDEX = OFF, STATISTICS_NORECOMPUTE = OFF, SORT_IN_TEMPDB = OFF, IGNORE_DUP_KEY = OFF, DROP_EXISTING = OFF, ONLINE = OFF, ALLOW_ROW_LOCKS = ON, ALLOW_PAGE_LOCKS = ON, OPTIMIZE_FOR_SEQUENTIAL_KEY = OFF) ON [PRIMARY]
GO
SET ANSI_PADDING ON
GO
/****** Object:  Index [IX_invoice_payments_salon_id_invoice_id_status_direction]    Script Date: 21/11/2026 01:38:05 م ******/
CREATE NONCLUSTERED INDEX [IX_invoice_payments_salon_id_invoice_id_status_direction] ON [dbo].[invoice_payments]
(
	[salon_id] ASC,
	[invoice_id] ASC,
	[status] ASC,
	[direction] ASC
)WITH (PAD_INDEX = OFF, STATISTICS_NORECOMPUTE = OFF, SORT_IN_TEMPDB = OFF, DROP_EXISTING = OFF, ONLINE = OFF, ALLOW_ROW_LOCKS = ON, ALLOW_PAGE_LOCKS = ON, OPTIMIZE_FOR_SEQUENTIAL_KEY = OFF) ON [PRIMARY]
GO
/****** Object:  Index [IX_invoice_payments_salon_id_parent_payment_id]    Script Date: 21/11/2026 01:38:05 م ******/
CREATE NONCLUSTERED INDEX [IX_invoice_payments_salon_id_parent_payment_id] ON [dbo].[invoice_payments]
(
	[salon_id] ASC,
	[parent_payment_id] ASC
)WITH (PAD_INDEX = OFF, STATISTICS_NORECOMPUTE = OFF, SORT_IN_TEMPDB = OFF, DROP_EXISTING = OFF, ONLINE = OFF, ALLOW_ROW_LOCKS = ON, ALLOW_PAGE_LOCKS = ON, OPTIMIZE_FOR_SEQUENTIAL_KEY = OFF) ON [PRIMARY]
GO
SET ANSI_PADDING ON
GO
/****** Object:  Index [IX_invoice_payments_salon_id_payment_number]    Script Date: 21/11/2026 01:38:05 م ******/
CREATE UNIQUE NONCLUSTERED INDEX [IX_invoice_payments_salon_id_payment_number] ON [dbo].[invoice_payments]
(
	[salon_id] ASC,
	[payment_number] ASC
)WITH (PAD_INDEX = OFF, STATISTICS_NORECOMPUTE = OFF, SORT_IN_TEMPDB = OFF, IGNORE_DUP_KEY = OFF, DROP_EXISTING = OFF, ONLINE = OFF, ALLOW_ROW_LOCKS = ON, ALLOW_PAGE_LOCKS = ON, OPTIMIZE_FOR_SEQUENTIAL_KEY = OFF) ON [PRIMARY]
GO
SET ANSI_PADDING ON
GO
/****** Object:  Index [IX_invoice_payments_salon_id_provider_code_snapshot_provider_transaction_id_direction]    Script Date: 21/11/2026 01:38:05 م ******/
CREATE UNIQUE NONCLUSTERED INDEX [IX_invoice_payments_salon_id_provider_code_snapshot_provider_transaction_id_direction] ON [dbo].[invoice_payments]
(
	[salon_id] ASC,
	[provider_code_snapshot] ASC,
	[provider_transaction_id] ASC,
	[direction] ASC
)
WHERE ([provider_transaction_id] IS NOT NULL)
WITH (PAD_INDEX = OFF, STATISTICS_NORECOMPUTE = OFF, SORT_IN_TEMPDB = OFF, IGNORE_DUP_KEY = OFF, DROP_EXISTING = OFF, ONLINE = OFF, ALLOW_ROW_LOCKS = ON, ALLOW_PAGE_LOCKS = ON, OPTIMIZE_FOR_SEQUENTIAL_KEY = OFF) ON [PRIMARY]
GO
/****** Object:  Index [IX_invoice_payments_salon_id_sales_return_id]    Script Date: 21/11/2026 01:38:05 م ******/
CREATE NONCLUSTERED INDEX [IX_invoice_payments_salon_id_sales_return_id] ON [dbo].[invoice_payments]
(
	[salon_id] ASC,
	[sales_return_id] ASC
)WITH (PAD_INDEX = OFF, STATISTICS_NORECOMPUTE = OFF, SORT_IN_TEMPDB = OFF, DROP_EXISTING = OFF, ONLINE = OFF, ALLOW_ROW_LOCKS = ON, ALLOW_PAGE_LOCKS = ON, OPTIMIZE_FOR_SEQUENTIAL_KEY = OFF) ON [PRIMARY]
GO
/****** Object:  Index [IX_invoice_payments_salon_payment_method_id_salon_id_payment_method_id]    Script Date: 21/11/2026 01:38:05 م ******/
CREATE NONCLUSTERED INDEX [IX_invoice_payments_salon_payment_method_id_salon_id_payment_method_id] ON [dbo].[invoice_payments]
(
	[salon_payment_method_id] ASC,
	[salon_id] ASC,
	[payment_method_id] ASC
)WITH (PAD_INDEX = OFF, STATISTICS_NORECOMPUTE = OFF, SORT_IN_TEMPDB = OFF, DROP_EXISTING = OFF, ONLINE = OFF, ALLOW_ROW_LOCKS = ON, ALLOW_PAGE_LOCKS = ON, OPTIMIZE_FOR_SEQUENTIAL_KEY = OFF) ON [PRIMARY]
GO
/****** Object:  Index [IX_invoice_status_history_invoice_id_salon_id_branch_id]    Script Date: 21/11/2026 01:38:05 م ******/
CREATE NONCLUSTERED INDEX [IX_invoice_status_history_invoice_id_salon_id_branch_id] ON [dbo].[invoice_status_history]
(
	[invoice_id] ASC,
	[salon_id] ASC,
	[branch_id] ASC
)WITH (PAD_INDEX = OFF, STATISTICS_NORECOMPUTE = OFF, SORT_IN_TEMPDB = OFF, DROP_EXISTING = OFF, ONLINE = OFF, ALLOW_ROW_LOCKS = ON, ALLOW_PAGE_LOCKS = ON, OPTIMIZE_FOR_SEQUENTIAL_KEY = OFF) ON [PRIMARY]
GO
/****** Object:  Index [IX_invoice_status_history_salon_id_invoice_id_changed_at_utc]    Script Date: 21/11/2026 01:38:05 م ******/
CREATE NONCLUSTERED INDEX [IX_invoice_status_history_salon_id_invoice_id_changed_at_utc] ON [dbo].[invoice_status_history]
(
	[salon_id] ASC,
	[invoice_id] ASC,
	[changed_at_utc] ASC
)WITH (PAD_INDEX = OFF, STATISTICS_NORECOMPUTE = OFF, SORT_IN_TEMPDB = OFF, DROP_EXISTING = OFF, ONLINE = OFF, ALLOW_ROW_LOCKS = ON, ALLOW_PAGE_LOCKS = ON, OPTIMIZE_FOR_SEQUENTIAL_KEY = OFF) ON [PRIMARY]
GO
SET ANSI_PADDING ON
GO
/****** Object:  Index [IX_languages_code]    Script Date: 21/11/2026 01:38:05 م ******/
CREATE UNIQUE NONCLUSTERED INDEX [IX_languages_code] ON [dbo].[languages]
(
	[code] ASC
)WITH (PAD_INDEX = OFF, STATISTICS_NORECOMPUTE = OFF, SORT_IN_TEMPDB = OFF, IGNORE_DUP_KEY = OFF, DROP_EXISTING = OFF, ONLINE = OFF, ALLOW_ROW_LOCKS = ON, ALLOW_PAGE_LOCKS = ON, OPTIMIZE_FOR_SEQUENTIAL_KEY = OFF) ON [PRIMARY]
GO
/****** Object:  Index [IX_languages_is_active_deleted_at_utc]    Script Date: 21/11/2026 01:38:05 م ******/
CREATE NONCLUSTERED INDEX [IX_languages_is_active_deleted_at_utc] ON [dbo].[languages]
(
	[is_active] ASC,
	[deleted_at_utc] ASC
)WITH (PAD_INDEX = OFF, STATISTICS_NORECOMPUTE = OFF, SORT_IN_TEMPDB = OFF, DROP_EXISTING = OFF, ONLINE = OFF, ALLOW_ROW_LOCKS = ON, ALLOW_PAGE_LOCKS = ON, OPTIMIZE_FOR_SEQUENTIAL_KEY = OFF) ON [PRIMARY]
GO
/****** Object:  Index [IX_loyalty_accounts_customer_id_salon_id]    Script Date: 21/11/2026 01:38:05 م ******/
CREATE NONCLUSTERED INDEX [IX_loyalty_accounts_customer_id_salon_id] ON [dbo].[loyalty_accounts]
(
	[customer_id] ASC,
	[salon_id] ASC
)WITH (PAD_INDEX = OFF, STATISTICS_NORECOMPUTE = OFF, SORT_IN_TEMPDB = OFF, DROP_EXISTING = OFF, ONLINE = OFF, ALLOW_ROW_LOCKS = ON, ALLOW_PAGE_LOCKS = ON, OPTIMIZE_FOR_SEQUENTIAL_KEY = OFF) ON [PRIMARY]
GO
/****** Object:  Index [IX_loyalty_accounts_salon_id_customer_id]    Script Date: 21/11/2026 01:38:05 م ******/
CREATE UNIQUE NONCLUSTERED INDEX [IX_loyalty_accounts_salon_id_customer_id] ON [dbo].[loyalty_accounts]
(
	[salon_id] ASC,
	[customer_id] ASC
)WITH (PAD_INDEX = OFF, STATISTICS_NORECOMPUTE = OFF, SORT_IN_TEMPDB = OFF, IGNORE_DUP_KEY = OFF, DROP_EXISTING = OFF, ONLINE = OFF, ALLOW_ROW_LOCKS = ON, ALLOW_PAGE_LOCKS = ON, OPTIMIZE_FOR_SEQUENTIAL_KEY = OFF) ON [PRIMARY]
GO
/****** Object:  Index [IX_loyalty_accounts_salon_id_last_transaction_at_utc]    Script Date: 21/11/2026 01:38:05 م ******/
CREATE NONCLUSTERED INDEX [IX_loyalty_accounts_salon_id_last_transaction_at_utc] ON [dbo].[loyalty_accounts]
(
	[salon_id] ASC,
	[last_transaction_at_utc] ASC
)WITH (PAD_INDEX = OFF, STATISTICS_NORECOMPUTE = OFF, SORT_IN_TEMPDB = OFF, DROP_EXISTING = OFF, ONLINE = OFF, ALLOW_ROW_LOCKS = ON, ALLOW_PAGE_LOCKS = ON, OPTIMIZE_FOR_SEQUENTIAL_KEY = OFF) ON [PRIMARY]
GO
/****** Object:  Index [IX_loyalty_transactions_branch_id_salon_id]    Script Date: 21/11/2026 01:38:05 م ******/
CREATE NONCLUSTERED INDEX [IX_loyalty_transactions_branch_id_salon_id] ON [dbo].[loyalty_transactions]
(
	[branch_id] ASC,
	[salon_id] ASC
)WITH (PAD_INDEX = OFF, STATISTICS_NORECOMPUTE = OFF, SORT_IN_TEMPDB = OFF, DROP_EXISTING = OFF, ONLINE = OFF, ALLOW_ROW_LOCKS = ON, ALLOW_PAGE_LOCKS = ON, OPTIMIZE_FOR_SEQUENTIAL_KEY = OFF) ON [PRIMARY]
GO
/****** Object:  Index [IX_loyalty_transactions_customer_id_salon_id]    Script Date: 21/11/2026 01:38:05 م ******/
CREATE NONCLUSTERED INDEX [IX_loyalty_transactions_customer_id_salon_id] ON [dbo].[loyalty_transactions]
(
	[customer_id] ASC,
	[salon_id] ASC
)WITH (PAD_INDEX = OFF, STATISTICS_NORECOMPUTE = OFF, SORT_IN_TEMPDB = OFF, DROP_EXISTING = OFF, ONLINE = OFF, ALLOW_ROW_LOCKS = ON, ALLOW_PAGE_LOCKS = ON, OPTIMIZE_FOR_SEQUENTIAL_KEY = OFF) ON [PRIMARY]
GO
/****** Object:  Index [IX_loyalty_transactions_invoice_id_salon_id_branch_id]    Script Date: 21/11/2026 01:38:05 م ******/
CREATE NONCLUSTERED INDEX [IX_loyalty_transactions_invoice_id_salon_id_branch_id] ON [dbo].[loyalty_transactions]
(
	[invoice_id] ASC,
	[salon_id] ASC,
	[branch_id] ASC
)WITH (PAD_INDEX = OFF, STATISTICS_NORECOMPUTE = OFF, SORT_IN_TEMPDB = OFF, DROP_EXISTING = OFF, ONLINE = OFF, ALLOW_ROW_LOCKS = ON, ALLOW_PAGE_LOCKS = ON, OPTIMIZE_FOR_SEQUENTIAL_KEY = OFF) ON [PRIMARY]
GO
/****** Object:  Index [IX_loyalty_transactions_invoice_line_id_salon_id_invoice_id]    Script Date: 21/11/2026 01:38:05 م ******/
CREATE NONCLUSTERED INDEX [IX_loyalty_transactions_invoice_line_id_salon_id_invoice_id] ON [dbo].[loyalty_transactions]
(
	[invoice_line_id] ASC,
	[salon_id] ASC,
	[invoice_id] ASC
)WITH (PAD_INDEX = OFF, STATISTICS_NORECOMPUTE = OFF, SORT_IN_TEMPDB = OFF, DROP_EXISTING = OFF, ONLINE = OFF, ALLOW_ROW_LOCKS = ON, ALLOW_PAGE_LOCKS = ON, OPTIMIZE_FOR_SEQUENTIAL_KEY = OFF) ON [PRIMARY]
GO
/****** Object:  Index [IX_loyalty_transactions_loyalty_account_id_salon_id_customer_id]    Script Date: 21/11/2026 01:38:05 م ******/
CREATE NONCLUSTERED INDEX [IX_loyalty_transactions_loyalty_account_id_salon_id_customer_id] ON [dbo].[loyalty_transactions]
(
	[loyalty_account_id] ASC,
	[salon_id] ASC,
	[customer_id] ASC
)WITH (PAD_INDEX = OFF, STATISTICS_NORECOMPUTE = OFF, SORT_IN_TEMPDB = OFF, DROP_EXISTING = OFF, ONLINE = OFF, ALLOW_ROW_LOCKS = ON, ALLOW_PAGE_LOCKS = ON, OPTIMIZE_FOR_SEQUENTIAL_KEY = OFF) ON [PRIMARY]
GO
/****** Object:  Index [IX_loyalty_transactions_reverses_transaction_id_salon_id_loyalty_account_id_customer_id]    Script Date: 21/11/2026 01:38:05 م ******/
CREATE NONCLUSTERED INDEX [IX_loyalty_transactions_reverses_transaction_id_salon_id_loyalty_account_id_customer_id] ON [dbo].[loyalty_transactions]
(
	[reverses_transaction_id] ASC,
	[salon_id] ASC,
	[loyalty_account_id] ASC,
	[customer_id] ASC
)WITH (PAD_INDEX = OFF, STATISTICS_NORECOMPUTE = OFF, SORT_IN_TEMPDB = OFF, DROP_EXISTING = OFF, ONLINE = OFF, ALLOW_ROW_LOCKS = ON, ALLOW_PAGE_LOCKS = ON, OPTIMIZE_FOR_SEQUENTIAL_KEY = OFF) ON [PRIMARY]
GO
/****** Object:  Index [IX_loyalty_transactions_sales_return_id_salon_id_branch_id_invoice_id]    Script Date: 21/11/2026 01:38:05 م ******/
CREATE NONCLUSTERED INDEX [IX_loyalty_transactions_sales_return_id_salon_id_branch_id_invoice_id] ON [dbo].[loyalty_transactions]
(
	[sales_return_id] ASC,
	[salon_id] ASC,
	[branch_id] ASC,
	[invoice_id] ASC
)WITH (PAD_INDEX = OFF, STATISTICS_NORECOMPUTE = OFF, SORT_IN_TEMPDB = OFF, DROP_EXISTING = OFF, ONLINE = OFF, ALLOW_ROW_LOCKS = ON, ALLOW_PAGE_LOCKS = ON, OPTIMIZE_FOR_SEQUENTIAL_KEY = OFF) ON [PRIMARY]
GO
/****** Object:  Index [IX_loyalty_transactions_salon_id_branch_id_occurred_at_utc]    Script Date: 21/11/2026 01:38:05 م ******/
CREATE NONCLUSTERED INDEX [IX_loyalty_transactions_salon_id_branch_id_occurred_at_utc] ON [dbo].[loyalty_transactions]
(
	[salon_id] ASC,
	[branch_id] ASC,
	[occurred_at_utc] ASC
)WITH (PAD_INDEX = OFF, STATISTICS_NORECOMPUTE = OFF, SORT_IN_TEMPDB = OFF, DROP_EXISTING = OFF, ONLINE = OFF, ALLOW_ROW_LOCKS = ON, ALLOW_PAGE_LOCKS = ON, OPTIMIZE_FOR_SEQUENTIAL_KEY = OFF) ON [PRIMARY]
GO
/****** Object:  Index [IX_loyalty_transactions_salon_id_customer_id_occurred_at_utc]    Script Date: 21/11/2026 01:38:05 م ******/
CREATE NONCLUSTERED INDEX [IX_loyalty_transactions_salon_id_customer_id_occurred_at_utc] ON [dbo].[loyalty_transactions]
(
	[salon_id] ASC,
	[customer_id] ASC,
	[occurred_at_utc] ASC
)WITH (PAD_INDEX = OFF, STATISTICS_NORECOMPUTE = OFF, SORT_IN_TEMPDB = OFF, DROP_EXISTING = OFF, ONLINE = OFF, ALLOW_ROW_LOCKS = ON, ALLOW_PAGE_LOCKS = ON, OPTIMIZE_FOR_SEQUENTIAL_KEY = OFF) ON [PRIMARY]
GO
SET ANSI_PADDING ON
GO
/****** Object:  Index [IX_loyalty_transactions_salon_id_idempotency_key]    Script Date: 21/11/2026 01:38:05 م ******/
CREATE UNIQUE NONCLUSTERED INDEX [IX_loyalty_transactions_salon_id_idempotency_key] ON [dbo].[loyalty_transactions]
(
	[salon_id] ASC,
	[idempotency_key] ASC
)WITH (PAD_INDEX = OFF, STATISTICS_NORECOMPUTE = OFF, SORT_IN_TEMPDB = OFF, IGNORE_DUP_KEY = OFF, DROP_EXISTING = OFF, ONLINE = OFF, ALLOW_ROW_LOCKS = ON, ALLOW_PAGE_LOCKS = ON, OPTIMIZE_FOR_SEQUENTIAL_KEY = OFF) ON [PRIMARY]
GO
/****** Object:  Index [IX_loyalty_transactions_salon_id_reverses_transaction_id]    Script Date: 21/11/2026 01:38:05 م ******/
CREATE UNIQUE NONCLUSTERED INDEX [IX_loyalty_transactions_salon_id_reverses_transaction_id] ON [dbo].[loyalty_transactions]
(
	[salon_id] ASC,
	[reverses_transaction_id] ASC
)
WHERE ([reverses_transaction_id] IS NOT NULL)
WITH (PAD_INDEX = OFF, STATISTICS_NORECOMPUTE = OFF, SORT_IN_TEMPDB = OFF, IGNORE_DUP_KEY = OFF, DROP_EXISTING = OFF, ONLINE = OFF, ALLOW_ROW_LOCKS = ON, ALLOW_PAGE_LOCKS = ON, OPTIMIZE_FOR_SEQUENTIAL_KEY = OFF) ON [PRIMARY]
GO
SET ANSI_PADDING ON
GO
/****** Object:  Index [IX_loyalty_transactions_salon_id_transaction_type_occurred_at_utc]    Script Date: 21/11/2026 01:38:05 م ******/
CREATE NONCLUSTERED INDEX [IX_loyalty_transactions_salon_id_transaction_type_occurred_at_utc] ON [dbo].[loyalty_transactions]
(
	[salon_id] ASC,
	[transaction_type] ASC,
	[occurred_at_utc] ASC
)WITH (PAD_INDEX = OFF, STATISTICS_NORECOMPUTE = OFF, SORT_IN_TEMPDB = OFF, DROP_EXISTING = OFF, ONLINE = OFF, ALLOW_ROW_LOCKS = ON, ALLOW_PAGE_LOCKS = ON, OPTIMIZE_FOR_SEQUENTIAL_KEY = OFF) ON [PRIMARY]
GO
/****** Object:  Index [IX_membership_plans_is_active_deleted_at_utc]    Script Date: 21/11/2026 01:38:05 م ******/
CREATE NONCLUSTERED INDEX [IX_membership_plans_is_active_deleted_at_utc] ON [dbo].[membership_plans]
(
	[is_active] ASC,
	[deleted_at_utc] ASC
)WITH (PAD_INDEX = OFF, STATISTICS_NORECOMPUTE = OFF, SORT_IN_TEMPDB = OFF, DROP_EXISTING = OFF, ONLINE = OFF, ALLOW_ROW_LOCKS = ON, ALLOW_PAGE_LOCKS = ON, OPTIMIZE_FOR_SEQUENTIAL_KEY = OFF) ON [PRIMARY]
GO
SET ANSI_PADDING ON
GO
/****** Object:  Index [IX_membership_plans_salon_id_code]    Script Date: 21/11/2026 01:38:05 م ******/
CREATE UNIQUE NONCLUSTERED INDEX [IX_membership_plans_salon_id_code] ON [dbo].[membership_plans]
(
	[salon_id] ASC,
	[code] ASC
)
WHERE ([deleted_at_utc] IS NULL)
WITH (PAD_INDEX = OFF, STATISTICS_NORECOMPUTE = OFF, SORT_IN_TEMPDB = OFF, IGNORE_DUP_KEY = OFF, DROP_EXISTING = OFF, ONLINE = OFF, ALLOW_ROW_LOCKS = ON, ALLOW_PAGE_LOCKS = ON, OPTIMIZE_FOR_SEQUENTIAL_KEY = OFF) ON [PRIMARY]
GO
SET ANSI_PADDING ON
GO
/****** Object:  Index [IX_membership_plans_salon_id_display_order_name_english]    Script Date: 21/11/2026 01:38:05 م ******/
CREATE NONCLUSTERED INDEX [IX_membership_plans_salon_id_display_order_name_english] ON [dbo].[membership_plans]
(
	[salon_id] ASC,
	[display_order] ASC,
	[name_english] ASC
)WITH (PAD_INDEX = OFF, STATISTICS_NORECOMPUTE = OFF, SORT_IN_TEMPDB = OFF, DROP_EXISTING = OFF, ONLINE = OFF, ALLOW_ROW_LOCKS = ON, ALLOW_PAGE_LOCKS = ON, OPTIMIZE_FOR_SEQUENTIAL_KEY = OFF) ON [PRIMARY]
GO
/****** Object:  Index [IX_membership_subscriptions_customer_id_salon_id]    Script Date: 21/11/2026 01:38:05 م ******/
CREATE NONCLUSTERED INDEX [IX_membership_subscriptions_customer_id_salon_id] ON [dbo].[membership_subscriptions]
(
	[customer_id] ASC,
	[salon_id] ASC
)WITH (PAD_INDEX = OFF, STATISTICS_NORECOMPUTE = OFF, SORT_IN_TEMPDB = OFF, DROP_EXISTING = OFF, ONLINE = OFF, ALLOW_ROW_LOCKS = ON, ALLOW_PAGE_LOCKS = ON, OPTIMIZE_FOR_SEQUENTIAL_KEY = OFF) ON [PRIMARY]
GO
/****** Object:  Index [IX_membership_subscriptions_membership_plan_id_salon_id]    Script Date: 21/11/2026 01:38:05 م ******/
CREATE NONCLUSTERED INDEX [IX_membership_subscriptions_membership_plan_id_salon_id] ON [dbo].[membership_subscriptions]
(
	[membership_plan_id] ASC,
	[salon_id] ASC
)WITH (PAD_INDEX = OFF, STATISTICS_NORECOMPUTE = OFF, SORT_IN_TEMPDB = OFF, DROP_EXISTING = OFF, ONLINE = OFF, ALLOW_ROW_LOCKS = ON, ALLOW_PAGE_LOCKS = ON, OPTIMIZE_FOR_SEQUENTIAL_KEY = OFF) ON [PRIMARY]
GO
/****** Object:  Index [IX_membership_subscriptions_purchase_branch_id_salon_id]    Script Date: 21/11/2026 01:38:05 م ******/
CREATE NONCLUSTERED INDEX [IX_membership_subscriptions_purchase_branch_id_salon_id] ON [dbo].[membership_subscriptions]
(
	[purchase_branch_id] ASC,
	[salon_id] ASC
)WITH (PAD_INDEX = OFF, STATISTICS_NORECOMPUTE = OFF, SORT_IN_TEMPDB = OFF, DROP_EXISTING = OFF, ONLINE = OFF, ALLOW_ROW_LOCKS = ON, ALLOW_PAGE_LOCKS = ON, OPTIMIZE_FOR_SEQUENTIAL_KEY = OFF) ON [PRIMARY]
GO
/****** Object:  Index [IX_membership_subscriptions_purchase_invoice_id_salon_id_purchase_branch_id]    Script Date: 21/11/2026 01:38:05 م ******/
CREATE NONCLUSTERED INDEX [IX_membership_subscriptions_purchase_invoice_id_salon_id_purchase_branch_id] ON [dbo].[membership_subscriptions]
(
	[purchase_invoice_id] ASC,
	[salon_id] ASC,
	[purchase_branch_id] ASC
)WITH (PAD_INDEX = OFF, STATISTICS_NORECOMPUTE = OFF, SORT_IN_TEMPDB = OFF, DROP_EXISTING = OFF, ONLINE = OFF, ALLOW_ROW_LOCKS = ON, ALLOW_PAGE_LOCKS = ON, OPTIMIZE_FOR_SEQUENTIAL_KEY = OFF) ON [PRIMARY]
GO
SET ANSI_PADDING ON
GO
/****** Object:  Index [IX_membership_subscriptions_purchase_invoice_line_id_salon_id_purchase_invoice_id_purchase_invoice_line_type_membership_plan_id]    Script Date: 21/11/2026 01:38:05 م ******/
CREATE NONCLUSTERED INDEX [IX_membership_subscriptions_purchase_invoice_line_id_salon_id_purchase_invoice_id_purchase_invoice_line_type_membership_plan_id] ON [dbo].[membership_subscriptions]
(
	[purchase_invoice_line_id] ASC,
	[salon_id] ASC,
	[purchase_invoice_id] ASC,
	[purchase_invoice_line_type] ASC,
	[membership_plan_id] ASC
)WITH (PAD_INDEX = OFF, STATISTICS_NORECOMPUTE = OFF, SORT_IN_TEMPDB = OFF, DROP_EXISTING = OFF, ONLINE = OFF, ALLOW_ROW_LOCKS = ON, ALLOW_PAGE_LOCKS = ON, OPTIMIZE_FOR_SEQUENTIAL_KEY = OFF) ON [PRIMARY]
GO
/****** Object:  Index [IX_membership_subscriptions_renewed_from_subscription_id_salon_id_customer_id_membership_plan_id]    Script Date: 21/11/2026 01:38:05 م ******/
CREATE NONCLUSTERED INDEX [IX_membership_subscriptions_renewed_from_subscription_id_salon_id_customer_id_membership_plan_id] ON [dbo].[membership_subscriptions]
(
	[renewed_from_subscription_id] ASC,
	[salon_id] ASC,
	[customer_id] ASC,
	[membership_plan_id] ASC
)WITH (PAD_INDEX = OFF, STATISTICS_NORECOMPUTE = OFF, SORT_IN_TEMPDB = OFF, DROP_EXISTING = OFF, ONLINE = OFF, ALLOW_ROW_LOCKS = ON, ALLOW_PAGE_LOCKS = ON, OPTIMIZE_FOR_SEQUENTIAL_KEY = OFF) ON [PRIMARY]
GO
/****** Object:  Index [IX_membership_subscriptions_salon_id_customer_id_start_date_expiry_date]    Script Date: 21/11/2026 01:38:05 م ******/
CREATE NONCLUSTERED INDEX [IX_membership_subscriptions_salon_id_customer_id_start_date_expiry_date] ON [dbo].[membership_subscriptions]
(
	[salon_id] ASC,
	[customer_id] ASC,
	[start_date] ASC,
	[expiry_date] ASC
)WITH (PAD_INDEX = OFF, STATISTICS_NORECOMPUTE = OFF, SORT_IN_TEMPDB = OFF, DROP_EXISTING = OFF, ONLINE = OFF, ALLOW_ROW_LOCKS = ON, ALLOW_PAGE_LOCKS = ON, OPTIMIZE_FOR_SEQUENTIAL_KEY = OFF) ON [PRIMARY]
GO
/****** Object:  Index [IX_membership_subscriptions_salon_id_membership_plan_id_purchase_date]    Script Date: 21/11/2026 01:38:05 م ******/
CREATE NONCLUSTERED INDEX [IX_membership_subscriptions_salon_id_membership_plan_id_purchase_date] ON [dbo].[membership_subscriptions]
(
	[salon_id] ASC,
	[membership_plan_id] ASC,
	[purchase_date] ASC
)WITH (PAD_INDEX = OFF, STATISTICS_NORECOMPUTE = OFF, SORT_IN_TEMPDB = OFF, DROP_EXISTING = OFF, ONLINE = OFF, ALLOW_ROW_LOCKS = ON, ALLOW_PAGE_LOCKS = ON, OPTIMIZE_FOR_SEQUENTIAL_KEY = OFF) ON [PRIMARY]
GO
/****** Object:  Index [IX_membership_subscriptions_salon_id_purchase_branch_id_purchase_date]    Script Date: 21/11/2026 01:38:05 م ******/
CREATE NONCLUSTERED INDEX [IX_membership_subscriptions_salon_id_purchase_branch_id_purchase_date] ON [dbo].[membership_subscriptions]
(
	[salon_id] ASC,
	[purchase_branch_id] ASC,
	[purchase_date] ASC
)WITH (PAD_INDEX = OFF, STATISTICS_NORECOMPUTE = OFF, SORT_IN_TEMPDB = OFF, DROP_EXISTING = OFF, ONLINE = OFF, ALLOW_ROW_LOCKS = ON, ALLOW_PAGE_LOCKS = ON, OPTIMIZE_FOR_SEQUENTIAL_KEY = OFF) ON [PRIMARY]
GO
/****** Object:  Index [IX_membership_subscriptions_salon_id_purchase_invoice_line_id]    Script Date: 21/11/2026 01:38:05 م ******/
CREATE UNIQUE NONCLUSTERED INDEX [IX_membership_subscriptions_salon_id_purchase_invoice_line_id] ON [dbo].[membership_subscriptions]
(
	[salon_id] ASC,
	[purchase_invoice_line_id] ASC
)
WHERE ([purchase_invoice_line_id] IS NOT NULL)
WITH (PAD_INDEX = OFF, STATISTICS_NORECOMPUTE = OFF, SORT_IN_TEMPDB = OFF, IGNORE_DUP_KEY = OFF, DROP_EXISTING = OFF, ONLINE = OFF, ALLOW_ROW_LOCKS = ON, ALLOW_PAGE_LOCKS = ON, OPTIMIZE_FOR_SEQUENTIAL_KEY = OFF) ON [PRIMARY]
GO
/****** Object:  Index [IX_membership_subscriptions_salon_id_renewed_from_subscription_id]    Script Date: 21/11/2026 01:38:05 م ******/
CREATE UNIQUE NONCLUSTERED INDEX [IX_membership_subscriptions_salon_id_renewed_from_subscription_id] ON [dbo].[membership_subscriptions]
(
	[salon_id] ASC,
	[renewed_from_subscription_id] ASC
)
WHERE ([renewed_from_subscription_id] IS NOT NULL)
WITH (PAD_INDEX = OFF, STATISTICS_NORECOMPUTE = OFF, SORT_IN_TEMPDB = OFF, IGNORE_DUP_KEY = OFF, DROP_EXISTING = OFF, ONLINE = OFF, ALLOW_ROW_LOCKS = ON, ALLOW_PAGE_LOCKS = ON, OPTIMIZE_FOR_SEQUENTIAL_KEY = OFF) ON [PRIMARY]
GO
SET ANSI_PADDING ON
GO
/****** Object:  Index [IX_module_catalog_code]    Script Date: 21/11/2026 01:38:05 م ******/
CREATE UNIQUE NONCLUSTERED INDEX [IX_module_catalog_code] ON [dbo].[module_catalog]
(
	[code] ASC
)WITH (PAD_INDEX = OFF, STATISTICS_NORECOMPUTE = OFF, SORT_IN_TEMPDB = OFF, IGNORE_DUP_KEY = OFF, DROP_EXISTING = OFF, ONLINE = OFF, ALLOW_ROW_LOCKS = ON, ALLOW_PAGE_LOCKS = ON, OPTIMIZE_FOR_SEQUENTIAL_KEY = OFF) ON [PRIMARY]
GO
/****** Object:  Index [IX_module_catalog_is_active_deleted_at_utc]    Script Date: 21/11/2026 01:38:05 م ******/
CREATE NONCLUSTERED INDEX [IX_module_catalog_is_active_deleted_at_utc] ON [dbo].[module_catalog]
(
	[is_active] ASC,
	[deleted_at_utc] ASC
)WITH (PAD_INDEX = OFF, STATISTICS_NORECOMPUTE = OFF, SORT_IN_TEMPDB = OFF, DROP_EXISTING = OFF, ONLINE = OFF, ALLOW_ROW_LOCKS = ON, ALLOW_PAGE_LOCKS = ON, OPTIMIZE_FOR_SEQUENTIAL_KEY = OFF) ON [PRIMARY]
GO
/****** Object:  Index [IX_module_catalog_parent_module_id]    Script Date: 21/11/2026 01:38:05 م ******/
CREATE NONCLUSTERED INDEX [IX_module_catalog_parent_module_id] ON [dbo].[module_catalog]
(
	[parent_module_id] ASC
)WITH (PAD_INDEX = OFF, STATISTICS_NORECOMPUTE = OFF, SORT_IN_TEMPDB = OFF, DROP_EXISTING = OFF, ONLINE = OFF, ALLOW_ROW_LOCKS = ON, ALLOW_PAGE_LOCKS = ON, OPTIMIZE_FOR_SEQUENTIAL_KEY = OFF) ON [PRIMARY]
GO
/****** Object:  Index [IX_module_dependencies_depends_on_module_id]    Script Date: 21/11/2026 01:38:05 م ******/
CREATE NONCLUSTERED INDEX [IX_module_dependencies_depends_on_module_id] ON [dbo].[module_dependencies]
(
	[depends_on_module_id] ASC
)WITH (PAD_INDEX = OFF, STATISTICS_NORECOMPUTE = OFF, SORT_IN_TEMPDB = OFF, DROP_EXISTING = OFF, ONLINE = OFF, ALLOW_ROW_LOCKS = ON, ALLOW_PAGE_LOCKS = ON, OPTIMIZE_FOR_SEQUENTIAL_KEY = OFF) ON [PRIMARY]
GO
/****** Object:  Index [IX_notification_templates_branch_id]    Script Date: 21/11/2026 01:38:05 م ******/
CREATE NONCLUSTERED INDEX [IX_notification_templates_branch_id] ON [dbo].[notification_templates]
(
	[branch_id] ASC
)WITH (PAD_INDEX = OFF, STATISTICS_NORECOMPUTE = OFF, SORT_IN_TEMPDB = OFF, DROP_EXISTING = OFF, ONLINE = OFF, ALLOW_ROW_LOCKS = ON, ALLOW_PAGE_LOCKS = ON, OPTIMIZE_FOR_SEQUENTIAL_KEY = OFF) ON [PRIMARY]
GO
/****** Object:  Index [IX_notification_templates_is_active_deleted_at_utc]    Script Date: 21/11/2026 01:38:05 م ******/
CREATE NONCLUSTERED INDEX [IX_notification_templates_is_active_deleted_at_utc] ON [dbo].[notification_templates]
(
	[is_active] ASC,
	[deleted_at_utc] ASC
)WITH (PAD_INDEX = OFF, STATISTICS_NORECOMPUTE = OFF, SORT_IN_TEMPDB = OFF, DROP_EXISTING = OFF, ONLINE = OFF, ALLOW_ROW_LOCKS = ON, ALLOW_PAGE_LOCKS = ON, OPTIMIZE_FOR_SEQUENTIAL_KEY = OFF) ON [PRIMARY]
GO
/****** Object:  Index [IX_notification_templates_language_id]    Script Date: 21/11/2026 01:38:05 م ******/
CREATE NONCLUSTERED INDEX [IX_notification_templates_language_id] ON [dbo].[notification_templates]
(
	[language_id] ASC
)WITH (PAD_INDEX = OFF, STATISTICS_NORECOMPUTE = OFF, SORT_IN_TEMPDB = OFF, DROP_EXISTING = OFF, ONLINE = OFF, ALLOW_ROW_LOCKS = ON, ALLOW_PAGE_LOCKS = ON, OPTIMIZE_FOR_SEQUENTIAL_KEY = OFF) ON [PRIMARY]
GO
/****** Object:  Index [IX_notification_templates_salon_id]    Script Date: 21/11/2026 01:38:05 م ******/
CREATE NONCLUSTERED INDEX [IX_notification_templates_salon_id] ON [dbo].[notification_templates]
(
	[salon_id] ASC
)WITH (PAD_INDEX = OFF, STATISTICS_NORECOMPUTE = OFF, SORT_IN_TEMPDB = OFF, DROP_EXISTING = OFF, ONLINE = OFF, ALLOW_ROW_LOCKS = ON, ALLOW_PAGE_LOCKS = ON, OPTIMIZE_FOR_SEQUENTIAL_KEY = OFF) ON [PRIMARY]
GO
SET ANSI_PADDING ON
GO
/****** Object:  Index [IX_notification_templates_scope_type_scope_id_code_channel_language_id]    Script Date: 21/11/2026 01:38:05 م ******/
CREATE UNIQUE NONCLUSTERED INDEX [IX_notification_templates_scope_type_scope_id_code_channel_language_id] ON [dbo].[notification_templates]
(
	[scope_type] ASC,
	[scope_id] ASC,
	[code] ASC,
	[channel] ASC,
	[language_id] ASC
)WITH (PAD_INDEX = OFF, STATISTICS_NORECOMPUTE = OFF, SORT_IN_TEMPDB = OFF, IGNORE_DUP_KEY = OFF, DROP_EXISTING = OFF, ONLINE = OFF, ALLOW_ROW_LOCKS = ON, ALLOW_PAGE_LOCKS = ON, OPTIMIZE_FOR_SEQUENTIAL_KEY = OFF) ON [PRIMARY]
GO
/****** Object:  Index [IX_outbox_messages_processed_at_utc_available_at_utc]    Script Date: 21/11/2026 01:38:05 م ******/
CREATE NONCLUSTERED INDEX [IX_outbox_messages_processed_at_utc_available_at_utc] ON [dbo].[outbox_messages]
(
	[processed_at_utc] ASC,
	[available_at_utc] ASC
)WITH (PAD_INDEX = OFF, STATISTICS_NORECOMPUTE = OFF, SORT_IN_TEMPDB = OFF, DROP_EXISTING = OFF, ONLINE = OFF, ALLOW_ROW_LOCKS = ON, ALLOW_PAGE_LOCKS = ON, OPTIMIZE_FOR_SEQUENTIAL_KEY = OFF) ON [PRIMARY]
GO
SET ANSI_PADDING ON
GO
/****** Object:  Index [IX_payment_method_catalog_code]    Script Date: 21/11/2026 01:38:05 م ******/
CREATE UNIQUE NONCLUSTERED INDEX [IX_payment_method_catalog_code] ON [dbo].[payment_method_catalog]
(
	[code] ASC
)WITH (PAD_INDEX = OFF, STATISTICS_NORECOMPUTE = OFF, SORT_IN_TEMPDB = OFF, IGNORE_DUP_KEY = OFF, DROP_EXISTING = OFF, ONLINE = OFF, ALLOW_ROW_LOCKS = ON, ALLOW_PAGE_LOCKS = ON, OPTIMIZE_FOR_SEQUENTIAL_KEY = OFF) ON [PRIMARY]
GO
/****** Object:  Index [IX_payment_method_catalog_is_active_deleted_at_utc]    Script Date: 21/11/2026 01:38:05 م ******/
CREATE NONCLUSTERED INDEX [IX_payment_method_catalog_is_active_deleted_at_utc] ON [dbo].[payment_method_catalog]
(
	[is_active] ASC,
	[deleted_at_utc] ASC
)WITH (PAD_INDEX = OFF, STATISTICS_NORECOMPUTE = OFF, SORT_IN_TEMPDB = OFF, DROP_EXISTING = OFF, ONLINE = OFF, ALLOW_ROW_LOCKS = ON, ALLOW_PAGE_LOCKS = ON, OPTIMIZE_FOR_SEQUENTIAL_KEY = OFF) ON [PRIMARY]
GO
/****** Object:  Index [IX_payroll_entries_employee_id_salon_id]    Script Date: 21/11/2026 01:38:05 م ******/
CREATE NONCLUSTERED INDEX [IX_payroll_entries_employee_id_salon_id] ON [dbo].[payroll_entries]
(
	[employee_id] ASC,
	[salon_id] ASC
)WITH (PAD_INDEX = OFF, STATISTICS_NORECOMPUTE = OFF, SORT_IN_TEMPDB = OFF, DROP_EXISTING = OFF, ONLINE = OFF, ALLOW_ROW_LOCKS = ON, ALLOW_PAGE_LOCKS = ON, OPTIMIZE_FOR_SEQUENTIAL_KEY = OFF) ON [PRIMARY]
GO
/****** Object:  Index [IX_payroll_entries_payroll_period_id_salon_id]    Script Date: 21/11/2026 01:38:05 م ******/
CREATE NONCLUSTERED INDEX [IX_payroll_entries_payroll_period_id_salon_id] ON [dbo].[payroll_entries]
(
	[payroll_period_id] ASC,
	[salon_id] ASC
)WITH (PAD_INDEX = OFF, STATISTICS_NORECOMPUTE = OFF, SORT_IN_TEMPDB = OFF, DROP_EXISTING = OFF, ONLINE = OFF, ALLOW_ROW_LOCKS = ON, ALLOW_PAGE_LOCKS = ON, OPTIMIZE_FOR_SEQUENTIAL_KEY = OFF) ON [PRIMARY]
GO
/****** Object:  Index [IX_payroll_entries_salon_id_payroll_period_id_employee_id]    Script Date: 21/11/2026 01:38:05 م ******/
CREATE UNIQUE NONCLUSTERED INDEX [IX_payroll_entries_salon_id_payroll_period_id_employee_id] ON [dbo].[payroll_entries]
(
	[salon_id] ASC,
	[payroll_period_id] ASC,
	[employee_id] ASC
)WITH (PAD_INDEX = OFF, STATISTICS_NORECOMPUTE = OFF, SORT_IN_TEMPDB = OFF, IGNORE_DUP_KEY = OFF, DROP_EXISTING = OFF, ONLINE = OFF, ALLOW_ROW_LOCKS = ON, ALLOW_PAGE_LOCKS = ON, OPTIMIZE_FOR_SEQUENTIAL_KEY = OFF) ON [PRIMARY]
GO
SET ANSI_PADDING ON
GO
/****** Object:  Index [IX_payroll_periods_salon_id_period_number]    Script Date: 21/11/2026 01:38:05 م ******/
CREATE UNIQUE NONCLUSTERED INDEX [IX_payroll_periods_salon_id_period_number] ON [dbo].[payroll_periods]
(
	[salon_id] ASC,
	[period_number] ASC
)WITH (PAD_INDEX = OFF, STATISTICS_NORECOMPUTE = OFF, SORT_IN_TEMPDB = OFF, IGNORE_DUP_KEY = OFF, DROP_EXISTING = OFF, ONLINE = OFF, ALLOW_ROW_LOCKS = ON, ALLOW_PAGE_LOCKS = ON, OPTIMIZE_FOR_SEQUENTIAL_KEY = OFF) ON [PRIMARY]
GO
/****** Object:  Index [IX_payroll_periods_salon_id_start_date_end_date]    Script Date: 21/11/2026 01:38:05 م ******/
CREATE NONCLUSTERED INDEX [IX_payroll_periods_salon_id_start_date_end_date] ON [dbo].[payroll_periods]
(
	[salon_id] ASC,
	[start_date] ASC,
	[end_date] ASC
)WITH (PAD_INDEX = OFF, STATISTICS_NORECOMPUTE = OFF, SORT_IN_TEMPDB = OFF, DROP_EXISTING = OFF, ONLINE = OFF, ALLOW_ROW_LOCKS = ON, ALLOW_PAGE_LOCKS = ON, OPTIMIZE_FOR_SEQUENTIAL_KEY = OFF) ON [PRIMARY]
GO
SET ANSI_PADDING ON
GO
/****** Object:  Index [IX_permissions_code]    Script Date: 21/11/2026 01:38:05 م ******/
CREATE UNIQUE NONCLUSTERED INDEX [IX_permissions_code] ON [dbo].[permissions]
(
	[code] ASC
)WITH (PAD_INDEX = OFF, STATISTICS_NORECOMPUTE = OFF, SORT_IN_TEMPDB = OFF, IGNORE_DUP_KEY = OFF, DROP_EXISTING = OFF, ONLINE = OFF, ALLOW_ROW_LOCKS = ON, ALLOW_PAGE_LOCKS = ON, OPTIMIZE_FOR_SEQUENTIAL_KEY = OFF) ON [PRIMARY]
GO
/****** Object:  Index [IX_permissions_is_active_deleted_at_utc]    Script Date: 21/11/2026 01:38:05 م ******/
CREATE NONCLUSTERED INDEX [IX_permissions_is_active_deleted_at_utc] ON [dbo].[permissions]
(
	[is_active] ASC,
	[deleted_at_utc] ASC
)WITH (PAD_INDEX = OFF, STATISTICS_NORECOMPUTE = OFF, SORT_IN_TEMPDB = OFF, DROP_EXISTING = OFF, ONLINE = OFF, ALLOW_ROW_LOCKS = ON, ALLOW_PAGE_LOCKS = ON, OPTIMIZE_FOR_SEQUENTIAL_KEY = OFF) ON [PRIMARY]
GO
/****** Object:  Index [IX_pos_held_bills_branch_id]    Script Date: 21/11/2026 01:38:05 م ******/
CREATE NONCLUSTERED INDEX [IX_pos_held_bills_branch_id] ON [dbo].[pos_held_bills]
(
	[branch_id] ASC
)WITH (PAD_INDEX = OFF, STATISTICS_NORECOMPUTE = OFF, SORT_IN_TEMPDB = OFF, DROP_EXISTING = OFF, ONLINE = OFF, ALLOW_ROW_LOCKS = ON, ALLOW_PAGE_LOCKS = ON, OPTIMIZE_FOR_SEQUENTIAL_KEY = OFF) ON [PRIMARY]
GO
/****** Object:  Index [IX_pos_held_bills_consumed_invoice_id]    Script Date: 21/11/2026 01:38:05 م ******/
CREATE UNIQUE NONCLUSTERED INDEX [IX_pos_held_bills_consumed_invoice_id] ON [dbo].[pos_held_bills]
(
	[consumed_invoice_id] ASC
)
WHERE ([consumed_invoice_id] IS NOT NULL)
WITH (PAD_INDEX = OFF, STATISTICS_NORECOMPUTE = OFF, SORT_IN_TEMPDB = OFF, IGNORE_DUP_KEY = OFF, DROP_EXISTING = OFF, ONLINE = OFF, ALLOW_ROW_LOCKS = ON, ALLOW_PAGE_LOCKS = ON, OPTIMIZE_FOR_SEQUENTIAL_KEY = OFF) ON [PRIMARY]
GO
/****** Object:  Index [IX_pos_held_bills_salon_id_branch_id_created_at_utc]    Script Date: 21/11/2026 01:38:05 م ******/
CREATE NONCLUSTERED INDEX [IX_pos_held_bills_salon_id_branch_id_created_at_utc] ON [dbo].[pos_held_bills]
(
	[salon_id] ASC,
	[branch_id] ASC,
	[created_at_utc] ASC
)
WHERE ([status]='ACTIVE')
WITH (PAD_INDEX = OFF, STATISTICS_NORECOMPUTE = OFF, SORT_IN_TEMPDB = OFF, DROP_EXISTING = OFF, ONLINE = OFF, ALLOW_ROW_LOCKS = ON, ALLOW_PAGE_LOCKS = ON, OPTIMIZE_FOR_SEQUENTIAL_KEY = OFF) ON [PRIMARY]
GO
/****** Object:  Index [IX_product_barcodes_is_active_deleted_at_utc]    Script Date: 21/11/2026 01:38:05 م ******/
CREATE NONCLUSTERED INDEX [IX_product_barcodes_is_active_deleted_at_utc] ON [dbo].[product_barcodes]
(
	[is_active] ASC,
	[deleted_at_utc] ASC
)WITH (PAD_INDEX = OFF, STATISTICS_NORECOMPUTE = OFF, SORT_IN_TEMPDB = OFF, DROP_EXISTING = OFF, ONLINE = OFF, ALLOW_ROW_LOCKS = ON, ALLOW_PAGE_LOCKS = ON, OPTIMIZE_FOR_SEQUENTIAL_KEY = OFF) ON [PRIMARY]
GO
/****** Object:  Index [IX_product_barcodes_product_id_salon_id]    Script Date: 21/11/2026 01:38:05 م ******/
CREATE NONCLUSTERED INDEX [IX_product_barcodes_product_id_salon_id] ON [dbo].[product_barcodes]
(
	[product_id] ASC,
	[salon_id] ASC
)WITH (PAD_INDEX = OFF, STATISTICS_NORECOMPUTE = OFF, SORT_IN_TEMPDB = OFF, DROP_EXISTING = OFF, ONLINE = OFF, ALLOW_ROW_LOCKS = ON, ALLOW_PAGE_LOCKS = ON, OPTIMIZE_FOR_SEQUENTIAL_KEY = OFF) ON [PRIMARY]
GO
SET ANSI_PADDING ON
GO
/****** Object:  Index [IX_product_barcodes_salon_id_barcode]    Script Date: 21/11/2026 01:38:05 م ******/
CREATE UNIQUE NONCLUSTERED INDEX [IX_product_barcodes_salon_id_barcode] ON [dbo].[product_barcodes]
(
	[salon_id] ASC,
	[barcode] ASC
)
WHERE ([deleted_at_utc] IS NULL)
WITH (PAD_INDEX = OFF, STATISTICS_NORECOMPUTE = OFF, SORT_IN_TEMPDB = OFF, IGNORE_DUP_KEY = OFF, DROP_EXISTING = OFF, ONLINE = OFF, ALLOW_ROW_LOCKS = ON, ALLOW_PAGE_LOCKS = ON, OPTIMIZE_FOR_SEQUENTIAL_KEY = OFF) ON [PRIMARY]
GO
/****** Object:  Index [IX_product_barcodes_salon_id_product_id_is_active_is_primary]    Script Date: 21/11/2026 01:38:05 م ******/
CREATE NONCLUSTERED INDEX [IX_product_barcodes_salon_id_product_id_is_active_is_primary] ON [dbo].[product_barcodes]
(
	[salon_id] ASC,
	[product_id] ASC,
	[is_active] ASC,
	[is_primary] ASC
)WITH (PAD_INDEX = OFF, STATISTICS_NORECOMPUTE = OFF, SORT_IN_TEMPDB = OFF, DROP_EXISTING = OFF, ONLINE = OFF, ALLOW_ROW_LOCKS = ON, ALLOW_PAGE_LOCKS = ON, OPTIMIZE_FOR_SEQUENTIAL_KEY = OFF) ON [PRIMARY]
GO
/****** Object:  Index [IX_products_is_active_deleted_at_utc]    Script Date: 21/11/2026 01:38:05 م ******/
CREATE NONCLUSTERED INDEX [IX_products_is_active_deleted_at_utc] ON [dbo].[products]
(
	[is_active] ASC,
	[deleted_at_utc] ASC
)WITH (PAD_INDEX = OFF, STATISTICS_NORECOMPUTE = OFF, SORT_IN_TEMPDB = OFF, DROP_EXISTING = OFF, ONLINE = OFF, ALLOW_ROW_LOCKS = ON, ALLOW_PAGE_LOCKS = ON, OPTIMIZE_FOR_SEQUENTIAL_KEY = OFF) ON [PRIMARY]
GO
SET ANSI_PADDING ON
GO
/****** Object:  Index [IX_products_salon_id_code]    Script Date: 21/11/2026 01:38:05 م ******/
CREATE UNIQUE NONCLUSTERED INDEX [IX_products_salon_id_code] ON [dbo].[products]
(
	[salon_id] ASC,
	[code] ASC
)
WHERE ([deleted_at_utc] IS NULL)
WITH (PAD_INDEX = OFF, STATISTICS_NORECOMPUTE = OFF, SORT_IN_TEMPDB = OFF, IGNORE_DUP_KEY = OFF, DROP_EXISTING = OFF, ONLINE = OFF, ALLOW_ROW_LOCKS = ON, ALLOW_PAGE_LOCKS = ON, OPTIMIZE_FOR_SEQUENTIAL_KEY = OFF) ON [PRIMARY]
GO
SET ANSI_PADDING ON
GO
/****** Object:  Index [IX_products_salon_id_display_order_name_english]    Script Date: 21/11/2026 01:38:05 م ******/
CREATE NONCLUSTERED INDEX [IX_products_salon_id_display_order_name_english] ON [dbo].[products]
(
	[salon_id] ASC,
	[display_order] ASC,
	[name_english] ASC
)WITH (PAD_INDEX = OFF, STATISTICS_NORECOMPUTE = OFF, SORT_IN_TEMPDB = OFF, DROP_EXISTING = OFF, ONLINE = OFF, ALLOW_ROW_LOCKS = ON, ALLOW_PAGE_LOCKS = ON, OPTIMIZE_FOR_SEQUENTIAL_KEY = OFF) ON [PRIMARY]
GO
/****** Object:  Index [IX_purchase_order_lines_product_id_salon_id]    Script Date: 21/11/2026 01:38:05 م ******/
CREATE NONCLUSTERED INDEX [IX_purchase_order_lines_product_id_salon_id] ON [dbo].[purchase_order_lines]
(
	[product_id] ASC,
	[salon_id] ASC
)WITH (PAD_INDEX = OFF, STATISTICS_NORECOMPUTE = OFF, SORT_IN_TEMPDB = OFF, DROP_EXISTING = OFF, ONLINE = OFF, ALLOW_ROW_LOCKS = ON, ALLOW_PAGE_LOCKS = ON, OPTIMIZE_FOR_SEQUENTIAL_KEY = OFF) ON [PRIMARY]
GO
/****** Object:  Index [IX_purchase_order_lines_purchase_order_id_salon_id]    Script Date: 21/11/2026 01:38:05 م ******/
CREATE NONCLUSTERED INDEX [IX_purchase_order_lines_purchase_order_id_salon_id] ON [dbo].[purchase_order_lines]
(
	[purchase_order_id] ASC,
	[salon_id] ASC
)WITH (PAD_INDEX = OFF, STATISTICS_NORECOMPUTE = OFF, SORT_IN_TEMPDB = OFF, DROP_EXISTING = OFF, ONLINE = OFF, ALLOW_ROW_LOCKS = ON, ALLOW_PAGE_LOCKS = ON, OPTIMIZE_FOR_SEQUENTIAL_KEY = OFF) ON [PRIMARY]
GO
/****** Object:  Index [IX_purchase_order_lines_salon_id_purchase_order_id_display_order]    Script Date: 21/11/2026 01:38:05 م ******/
CREATE UNIQUE NONCLUSTERED INDEX [IX_purchase_order_lines_salon_id_purchase_order_id_display_order] ON [dbo].[purchase_order_lines]
(
	[salon_id] ASC,
	[purchase_order_id] ASC,
	[display_order] ASC
)WITH (PAD_INDEX = OFF, STATISTICS_NORECOMPUTE = OFF, SORT_IN_TEMPDB = OFF, IGNORE_DUP_KEY = OFF, DROP_EXISTING = OFF, ONLINE = OFF, ALLOW_ROW_LOCKS = ON, ALLOW_PAGE_LOCKS = ON, OPTIMIZE_FOR_SEQUENTIAL_KEY = OFF) ON [PRIMARY]
GO
/****** Object:  Index [IX_purchase_order_lines_salon_id_purchase_order_id_product_id]    Script Date: 21/11/2026 01:38:05 م ******/
CREATE UNIQUE NONCLUSTERED INDEX [IX_purchase_order_lines_salon_id_purchase_order_id_product_id] ON [dbo].[purchase_order_lines]
(
	[salon_id] ASC,
	[purchase_order_id] ASC,
	[product_id] ASC
)WITH (PAD_INDEX = OFF, STATISTICS_NORECOMPUTE = OFF, SORT_IN_TEMPDB = OFF, IGNORE_DUP_KEY = OFF, DROP_EXISTING = OFF, ONLINE = OFF, ALLOW_ROW_LOCKS = ON, ALLOW_PAGE_LOCKS = ON, OPTIMIZE_FOR_SEQUENTIAL_KEY = OFF) ON [PRIMARY]
GO
/****** Object:  Index [IX_purchase_order_status_history_purchase_order_id_salon_id]    Script Date: 21/11/2026 01:38:05 م ******/
CREATE NONCLUSTERED INDEX [IX_purchase_order_status_history_purchase_order_id_salon_id] ON [dbo].[purchase_order_status_history]
(
	[purchase_order_id] ASC,
	[salon_id] ASC
)WITH (PAD_INDEX = OFF, STATISTICS_NORECOMPUTE = OFF, SORT_IN_TEMPDB = OFF, DROP_EXISTING = OFF, ONLINE = OFF, ALLOW_ROW_LOCKS = ON, ALLOW_PAGE_LOCKS = ON, OPTIMIZE_FOR_SEQUENTIAL_KEY = OFF) ON [PRIMARY]
GO
/****** Object:  Index [IX_purchase_order_status_history_salon_id_purchase_order_id_changed_at_utc]    Script Date: 21/11/2026 01:38:05 م ******/
CREATE NONCLUSTERED INDEX [IX_purchase_order_status_history_salon_id_purchase_order_id_changed_at_utc] ON [dbo].[purchase_order_status_history]
(
	[salon_id] ASC,
	[purchase_order_id] ASC,
	[changed_at_utc] ASC
)WITH (PAD_INDEX = OFF, STATISTICS_NORECOMPUTE = OFF, SORT_IN_TEMPDB = OFF, DROP_EXISTING = OFF, ONLINE = OFF, ALLOW_ROW_LOCKS = ON, ALLOW_PAGE_LOCKS = ON, OPTIMIZE_FOR_SEQUENTIAL_KEY = OFF) ON [PRIMARY]
GO
/****** Object:  Index [IX_purchase_orders_branch_id_salon_id]    Script Date: 21/11/2026 01:38:05 م ******/
CREATE NONCLUSTERED INDEX [IX_purchase_orders_branch_id_salon_id] ON [dbo].[purchase_orders]
(
	[branch_id] ASC,
	[salon_id] ASC
)WITH (PAD_INDEX = OFF, STATISTICS_NORECOMPUTE = OFF, SORT_IN_TEMPDB = OFF, DROP_EXISTING = OFF, ONLINE = OFF, ALLOW_ROW_LOCKS = ON, ALLOW_PAGE_LOCKS = ON, OPTIMIZE_FOR_SEQUENTIAL_KEY = OFF) ON [PRIMARY]
GO
SET ANSI_PADDING ON
GO
/****** Object:  Index [IX_purchase_orders_salon_id_branch_id_local_order_date_status]    Script Date: 21/11/2026 01:38:05 م ******/
CREATE NONCLUSTERED INDEX [IX_purchase_orders_salon_id_branch_id_local_order_date_status] ON [dbo].[purchase_orders]
(
	[salon_id] ASC,
	[branch_id] ASC,
	[local_order_date] ASC,
	[status] ASC
)WITH (PAD_INDEX = OFF, STATISTICS_NORECOMPUTE = OFF, SORT_IN_TEMPDB = OFF, DROP_EXISTING = OFF, ONLINE = OFF, ALLOW_ROW_LOCKS = ON, ALLOW_PAGE_LOCKS = ON, OPTIMIZE_FOR_SEQUENTIAL_KEY = OFF) ON [PRIMARY]
GO
SET ANSI_PADDING ON
GO
/****** Object:  Index [IX_purchase_orders_salon_id_purchase_order_number]    Script Date: 21/11/2026 01:38:05 م ******/
CREATE UNIQUE NONCLUSTERED INDEX [IX_purchase_orders_salon_id_purchase_order_number] ON [dbo].[purchase_orders]
(
	[salon_id] ASC,
	[purchase_order_number] ASC
)
WHERE ([purchase_order_number] IS NOT NULL)
WITH (PAD_INDEX = OFF, STATISTICS_NORECOMPUTE = OFF, SORT_IN_TEMPDB = OFF, IGNORE_DUP_KEY = OFF, DROP_EXISTING = OFF, ONLINE = OFF, ALLOW_ROW_LOCKS = ON, ALLOW_PAGE_LOCKS = ON, OPTIMIZE_FOR_SEQUENTIAL_KEY = OFF) ON [PRIMARY]
GO
/****** Object:  Index [IX_purchase_orders_salon_id_supplier_id_local_order_date]    Script Date: 21/11/2026 01:38:05 م ******/
CREATE NONCLUSTERED INDEX [IX_purchase_orders_salon_id_supplier_id_local_order_date] ON [dbo].[purchase_orders]
(
	[salon_id] ASC,
	[supplier_id] ASC,
	[local_order_date] ASC
)WITH (PAD_INDEX = OFF, STATISTICS_NORECOMPUTE = OFF, SORT_IN_TEMPDB = OFF, DROP_EXISTING = OFF, ONLINE = OFF, ALLOW_ROW_LOCKS = ON, ALLOW_PAGE_LOCKS = ON, OPTIMIZE_FOR_SEQUENTIAL_KEY = OFF) ON [PRIMARY]
GO
/****** Object:  Index [IX_purchase_orders_supplier_id_salon_id]    Script Date: 21/11/2026 01:38:05 م ******/
CREATE NONCLUSTERED INDEX [IX_purchase_orders_supplier_id_salon_id] ON [dbo].[purchase_orders]
(
	[supplier_id] ASC,
	[salon_id] ASC
)WITH (PAD_INDEX = OFF, STATISTICS_NORECOMPUTE = OFF, SORT_IN_TEMPDB = OFF, DROP_EXISTING = OFF, ONLINE = OFF, ALLOW_ROW_LOCKS = ON, ALLOW_PAGE_LOCKS = ON, OPTIMIZE_FOR_SEQUENTIAL_KEY = OFF) ON [PRIMARY]
GO
/****** Object:  Index [IX_role_permissions_permission_id]    Script Date: 21/11/2026 01:38:05 م ******/
CREATE NONCLUSTERED INDEX [IX_role_permissions_permission_id] ON [dbo].[role_permissions]
(
	[permission_id] ASC
)WITH (PAD_INDEX = OFF, STATISTICS_NORECOMPUTE = OFF, SORT_IN_TEMPDB = OFF, DROP_EXISTING = OFF, ONLINE = OFF, ALLOW_ROW_LOCKS = ON, ALLOW_PAGE_LOCKS = ON, OPTIMIZE_FOR_SEQUENTIAL_KEY = OFF) ON [PRIMARY]
GO
/****** Object:  Index [IX_roles_is_active_deleted_at_utc]    Script Date: 21/11/2026 01:38:05 م ******/
CREATE NONCLUSTERED INDEX [IX_roles_is_active_deleted_at_utc] ON [dbo].[roles]
(
	[is_active] ASC,
	[deleted_at_utc] ASC
)WITH (PAD_INDEX = OFF, STATISTICS_NORECOMPUTE = OFF, SORT_IN_TEMPDB = OFF, DROP_EXISTING = OFF, ONLINE = OFF, ALLOW_ROW_LOCKS = ON, ALLOW_PAGE_LOCKS = ON, OPTIMIZE_FOR_SEQUENTIAL_KEY = OFF) ON [PRIMARY]
GO
SET ANSI_PADDING ON
GO
/****** Object:  Index [IX_roles_salon_id_code]    Script Date: 21/11/2026 01:38:05 م ******/
CREATE UNIQUE NONCLUSTERED INDEX [IX_roles_salon_id_code] ON [dbo].[roles]
(
	[salon_id] ASC,
	[code] ASC
)WITH (PAD_INDEX = OFF, STATISTICS_NORECOMPUTE = OFF, SORT_IN_TEMPDB = OFF, IGNORE_DUP_KEY = OFF, DROP_EXISTING = OFF, ONLINE = OFF, ALLOW_ROW_LOCKS = ON, ALLOW_PAGE_LOCKS = ON, OPTIMIZE_FOR_SEQUENTIAL_KEY = OFF) ON [PRIMARY]
GO
/****** Object:  Index [IX_sales_return_lines_invoice_line_id_salon_id_invoice_id]    Script Date: 21/11/2026 01:38:05 م ******/
CREATE NONCLUSTERED INDEX [IX_sales_return_lines_invoice_line_id_salon_id_invoice_id] ON [dbo].[sales_return_lines]
(
	[invoice_line_id] ASC,
	[salon_id] ASC,
	[invoice_id] ASC
)WITH (PAD_INDEX = OFF, STATISTICS_NORECOMPUTE = OFF, SORT_IN_TEMPDB = OFF, DROP_EXISTING = OFF, ONLINE = OFF, ALLOW_ROW_LOCKS = ON, ALLOW_PAGE_LOCKS = ON, OPTIMIZE_FOR_SEQUENTIAL_KEY = OFF) ON [PRIMARY]
GO
/****** Object:  Index [IX_sales_return_lines_sales_return_id_salon_id_branch_id_invoice_id]    Script Date: 21/11/2026 01:38:05 م ******/
CREATE NONCLUSTERED INDEX [IX_sales_return_lines_sales_return_id_salon_id_branch_id_invoice_id] ON [dbo].[sales_return_lines]
(
	[sales_return_id] ASC,
	[salon_id] ASC,
	[branch_id] ASC,
	[invoice_id] ASC
)WITH (PAD_INDEX = OFF, STATISTICS_NORECOMPUTE = OFF, SORT_IN_TEMPDB = OFF, DROP_EXISTING = OFF, ONLINE = OFF, ALLOW_ROW_LOCKS = ON, ALLOW_PAGE_LOCKS = ON, OPTIMIZE_FOR_SEQUENTIAL_KEY = OFF) ON [PRIMARY]
GO
/****** Object:  Index [IX_sales_return_lines_salon_id_invoice_id_invoice_line_id]    Script Date: 21/11/2026 01:38:05 م ******/
CREATE NONCLUSTERED INDEX [IX_sales_return_lines_salon_id_invoice_id_invoice_line_id] ON [dbo].[sales_return_lines]
(
	[salon_id] ASC,
	[invoice_id] ASC,
	[invoice_line_id] ASC
)WITH (PAD_INDEX = OFF, STATISTICS_NORECOMPUTE = OFF, SORT_IN_TEMPDB = OFF, DROP_EXISTING = OFF, ONLINE = OFF, ALLOW_ROW_LOCKS = ON, ALLOW_PAGE_LOCKS = ON, OPTIMIZE_FOR_SEQUENTIAL_KEY = OFF) ON [PRIMARY]
GO
/****** Object:  Index [IX_sales_return_lines_salon_id_sales_return_id_invoice_line_id]    Script Date: 21/11/2026 01:38:05 م ******/
CREATE UNIQUE NONCLUSTERED INDEX [IX_sales_return_lines_salon_id_sales_return_id_invoice_line_id] ON [dbo].[sales_return_lines]
(
	[salon_id] ASC,
	[sales_return_id] ASC,
	[invoice_line_id] ASC
)WITH (PAD_INDEX = OFF, STATISTICS_NORECOMPUTE = OFF, SORT_IN_TEMPDB = OFF, IGNORE_DUP_KEY = OFF, DROP_EXISTING = OFF, ONLINE = OFF, ALLOW_ROW_LOCKS = ON, ALLOW_PAGE_LOCKS = ON, OPTIMIZE_FOR_SEQUENTIAL_KEY = OFF) ON [PRIMARY]
GO
/****** Object:  Index [IX_sales_return_status_history_sales_return_id_salon_id_branch_id]    Script Date: 21/11/2026 01:38:05 م ******/
CREATE NONCLUSTERED INDEX [IX_sales_return_status_history_sales_return_id_salon_id_branch_id] ON [dbo].[sales_return_status_history]
(
	[sales_return_id] ASC,
	[salon_id] ASC,
	[branch_id] ASC
)WITH (PAD_INDEX = OFF, STATISTICS_NORECOMPUTE = OFF, SORT_IN_TEMPDB = OFF, DROP_EXISTING = OFF, ONLINE = OFF, ALLOW_ROW_LOCKS = ON, ALLOW_PAGE_LOCKS = ON, OPTIMIZE_FOR_SEQUENTIAL_KEY = OFF) ON [PRIMARY]
GO
/****** Object:  Index [IX_sales_return_status_history_salon_id_sales_return_id_changed_at_utc]    Script Date: 21/11/2026 01:38:05 م ******/
CREATE NONCLUSTERED INDEX [IX_sales_return_status_history_salon_id_sales_return_id_changed_at_utc] ON [dbo].[sales_return_status_history]
(
	[salon_id] ASC,
	[sales_return_id] ASC,
	[changed_at_utc] ASC
)WITH (PAD_INDEX = OFF, STATISTICS_NORECOMPUTE = OFF, SORT_IN_TEMPDB = OFF, DROP_EXISTING = OFF, ONLINE = OFF, ALLOW_ROW_LOCKS = ON, ALLOW_PAGE_LOCKS = ON, OPTIMIZE_FOR_SEQUENTIAL_KEY = OFF) ON [PRIMARY]
GO
/****** Object:  Index [IX_sales_returns_invoice_id_salon_id_branch_id]    Script Date: 21/11/2026 01:38:05 م ******/
CREATE NONCLUSTERED INDEX [IX_sales_returns_invoice_id_salon_id_branch_id] ON [dbo].[sales_returns]
(
	[invoice_id] ASC,
	[salon_id] ASC,
	[branch_id] ASC
)WITH (PAD_INDEX = OFF, STATISTICS_NORECOMPUTE = OFF, SORT_IN_TEMPDB = OFF, DROP_EXISTING = OFF, ONLINE = OFF, ALLOW_ROW_LOCKS = ON, ALLOW_PAGE_LOCKS = ON, OPTIMIZE_FOR_SEQUENTIAL_KEY = OFF) ON [PRIMARY]
GO
SET ANSI_PADDING ON
GO
/****** Object:  Index [IX_sales_returns_salon_id_branch_id_local_business_date_status]    Script Date: 21/11/2026 01:38:05 م ******/
CREATE NONCLUSTERED INDEX [IX_sales_returns_salon_id_branch_id_local_business_date_status] ON [dbo].[sales_returns]
(
	[salon_id] ASC,
	[branch_id] ASC,
	[local_business_date] ASC,
	[status] ASC
)WITH (PAD_INDEX = OFF, STATISTICS_NORECOMPUTE = OFF, SORT_IN_TEMPDB = OFF, DROP_EXISTING = OFF, ONLINE = OFF, ALLOW_ROW_LOCKS = ON, ALLOW_PAGE_LOCKS = ON, OPTIMIZE_FOR_SEQUENTIAL_KEY = OFF) ON [PRIMARY]
GO
SET ANSI_PADDING ON
GO
/****** Object:  Index [IX_sales_returns_salon_id_idempotency_key]    Script Date: 21/11/2026 01:38:05 م ******/
CREATE UNIQUE NONCLUSTERED INDEX [IX_sales_returns_salon_id_idempotency_key] ON [dbo].[sales_returns]
(
	[salon_id] ASC,
	[idempotency_key] ASC
)
WHERE ([idempotency_key] IS NOT NULL)
WITH (PAD_INDEX = OFF, STATISTICS_NORECOMPUTE = OFF, SORT_IN_TEMPDB = OFF, IGNORE_DUP_KEY = OFF, DROP_EXISTING = OFF, ONLINE = OFF, ALLOW_ROW_LOCKS = ON, ALLOW_PAGE_LOCKS = ON, OPTIMIZE_FOR_SEQUENTIAL_KEY = OFF) ON [PRIMARY]
GO
SET ANSI_PADDING ON
GO
/****** Object:  Index [IX_sales_returns_salon_id_invoice_id_status]    Script Date: 21/11/2026 01:38:05 م ******/
CREATE NONCLUSTERED INDEX [IX_sales_returns_salon_id_invoice_id_status] ON [dbo].[sales_returns]
(
	[salon_id] ASC,
	[invoice_id] ASC,
	[status] ASC
)WITH (PAD_INDEX = OFF, STATISTICS_NORECOMPUTE = OFF, SORT_IN_TEMPDB = OFF, DROP_EXISTING = OFF, ONLINE = OFF, ALLOW_ROW_LOCKS = ON, ALLOW_PAGE_LOCKS = ON, OPTIMIZE_FOR_SEQUENTIAL_KEY = OFF) ON [PRIMARY]
GO
SET ANSI_PADDING ON
GO
/****** Object:  Index [IX_sales_returns_salon_id_return_number]    Script Date: 21/11/2026 01:38:05 م ******/
CREATE UNIQUE NONCLUSTERED INDEX [IX_sales_returns_salon_id_return_number] ON [dbo].[sales_returns]
(
	[salon_id] ASC,
	[return_number] ASC
)WITH (PAD_INDEX = OFF, STATISTICS_NORECOMPUTE = OFF, SORT_IN_TEMPDB = OFF, IGNORE_DUP_KEY = OFF, DROP_EXISTING = OFF, ONLINE = OFF, ALLOW_ROW_LOCKS = ON, ALLOW_PAGE_LOCKS = ON, OPTIMIZE_FOR_SEQUENTIAL_KEY = OFF) ON [PRIMARY]
GO
/****** Object:  Index [IX_salon_invoices_appointment_id_salon_id_branch_id]    Script Date: 21/11/2026 01:38:05 م ******/
CREATE NONCLUSTERED INDEX [IX_salon_invoices_appointment_id_salon_id_branch_id] ON [dbo].[salon_invoices]
(
	[appointment_id] ASC,
	[salon_id] ASC,
	[branch_id] ASC
)WITH (PAD_INDEX = OFF, STATISTICS_NORECOMPUTE = OFF, SORT_IN_TEMPDB = OFF, DROP_EXISTING = OFF, ONLINE = OFF, ALLOW_ROW_LOCKS = ON, ALLOW_PAGE_LOCKS = ON, OPTIMIZE_FOR_SEQUENTIAL_KEY = OFF) ON [PRIMARY]
GO
/****** Object:  Index [IX_salon_invoices_branch_id_salon_id]    Script Date: 21/11/2026 01:38:05 م ******/
CREATE NONCLUSTERED INDEX [IX_salon_invoices_branch_id_salon_id] ON [dbo].[salon_invoices]
(
	[branch_id] ASC,
	[salon_id] ASC
)WITH (PAD_INDEX = OFF, STATISTICS_NORECOMPUTE = OFF, SORT_IN_TEMPDB = OFF, DROP_EXISTING = OFF, ONLINE = OFF, ALLOW_ROW_LOCKS = ON, ALLOW_PAGE_LOCKS = ON, OPTIMIZE_FOR_SEQUENTIAL_KEY = OFF) ON [PRIMARY]
GO
/****** Object:  Index [IX_salon_invoices_customer_id_salon_id]    Script Date: 21/11/2026 01:38:05 م ******/
CREATE NONCLUSTERED INDEX [IX_salon_invoices_customer_id_salon_id] ON [dbo].[salon_invoices]
(
	[customer_id] ASC,
	[salon_id] ASC
)WITH (PAD_INDEX = OFF, STATISTICS_NORECOMPUTE = OFF, SORT_IN_TEMPDB = OFF, DROP_EXISTING = OFF, ONLINE = OFF, ALLOW_ROW_LOCKS = ON, ALLOW_PAGE_LOCKS = ON, OPTIMIZE_FOR_SEQUENTIAL_KEY = OFF) ON [PRIMARY]
GO
/****** Object:  Index [IX_salon_invoices_salon_id_appointment_id]    Script Date: 21/11/2026 01:38:05 م ******/
CREATE UNIQUE NONCLUSTERED INDEX [IX_salon_invoices_salon_id_appointment_id] ON [dbo].[salon_invoices]
(
	[salon_id] ASC,
	[appointment_id] ASC
)
WHERE ([appointment_id] IS NOT NULL AND [commercial_status]<>'VOIDED')
WITH (PAD_INDEX = OFF, STATISTICS_NORECOMPUTE = OFF, SORT_IN_TEMPDB = OFF, IGNORE_DUP_KEY = OFF, DROP_EXISTING = OFF, ONLINE = OFF, ALLOW_ROW_LOCKS = ON, ALLOW_PAGE_LOCKS = ON, OPTIMIZE_FOR_SEQUENTIAL_KEY = OFF) ON [PRIMARY]
GO
SET ANSI_PADDING ON
GO
/****** Object:  Index [IX_salon_invoices_salon_id_branch_id_local_business_date_commercial_status]    Script Date: 21/11/2026 01:38:05 م ******/
CREATE NONCLUSTERED INDEX [IX_salon_invoices_salon_id_branch_id_local_business_date_commercial_status] ON [dbo].[salon_invoices]
(
	[salon_id] ASC,
	[branch_id] ASC,
	[local_business_date] ASC,
	[commercial_status] ASC
)WITH (PAD_INDEX = OFF, STATISTICS_NORECOMPUTE = OFF, SORT_IN_TEMPDB = OFF, DROP_EXISTING = OFF, ONLINE = OFF, ALLOW_ROW_LOCKS = ON, ALLOW_PAGE_LOCKS = ON, OPTIMIZE_FOR_SEQUENTIAL_KEY = OFF) ON [PRIMARY]
GO
SET ANSI_PADDING ON
GO
/****** Object:  Index [IX_salon_invoices_salon_id_branch_id_settlement_status_local_business_date]    Script Date: 21/11/2026 01:38:05 م ******/
CREATE NONCLUSTERED INDEX [IX_salon_invoices_salon_id_branch_id_settlement_status_local_business_date] ON [dbo].[salon_invoices]
(
	[salon_id] ASC,
	[branch_id] ASC,
	[settlement_status] ASC,
	[local_business_date] ASC
)WITH (PAD_INDEX = OFF, STATISTICS_NORECOMPUTE = OFF, SORT_IN_TEMPDB = OFF, DROP_EXISTING = OFF, ONLINE = OFF, ALLOW_ROW_LOCKS = ON, ALLOW_PAGE_LOCKS = ON, OPTIMIZE_FOR_SEQUENTIAL_KEY = OFF) ON [PRIMARY]
GO
SET ANSI_PADDING ON
GO
/****** Object:  Index [IX_salon_invoices_salon_id_completion_idempotency_key]    Script Date: 21/11/2026 01:38:05 م ******/
CREATE UNIQUE NONCLUSTERED INDEX [IX_salon_invoices_salon_id_completion_idempotency_key] ON [dbo].[salon_invoices]
(
	[salon_id] ASC,
	[completion_idempotency_key] ASC
)
WHERE ([completion_idempotency_key] IS NOT NULL)
WITH (PAD_INDEX = OFF, STATISTICS_NORECOMPUTE = OFF, SORT_IN_TEMPDB = OFF, IGNORE_DUP_KEY = OFF, DROP_EXISTING = OFF, ONLINE = OFF, ALLOW_ROW_LOCKS = ON, ALLOW_PAGE_LOCKS = ON, OPTIMIZE_FOR_SEQUENTIAL_KEY = OFF) ON [PRIMARY]
GO
/****** Object:  Index [IX_salon_invoices_salon_id_customer_id_local_business_date]    Script Date: 21/11/2026 01:38:05 م ******/
CREATE NONCLUSTERED INDEX [IX_salon_invoices_salon_id_customer_id_local_business_date] ON [dbo].[salon_invoices]
(
	[salon_id] ASC,
	[customer_id] ASC,
	[local_business_date] ASC
)WITH (PAD_INDEX = OFF, STATISTICS_NORECOMPUTE = OFF, SORT_IN_TEMPDB = OFF, DROP_EXISTING = OFF, ONLINE = OFF, ALLOW_ROW_LOCKS = ON, ALLOW_PAGE_LOCKS = ON, OPTIMIZE_FOR_SEQUENTIAL_KEY = OFF) ON [PRIMARY]
GO
SET ANSI_PADDING ON
GO
/****** Object:  Index [IX_salon_invoices_salon_id_invoice_number]    Script Date: 21/11/2026 01:38:05 م ******/
CREATE UNIQUE NONCLUSTERED INDEX [IX_salon_invoices_salon_id_invoice_number] ON [dbo].[salon_invoices]
(
	[salon_id] ASC,
	[invoice_number] ASC
)
WHERE ([invoice_number] IS NOT NULL)
WITH (PAD_INDEX = OFF, STATISTICS_NORECOMPUTE = OFF, SORT_IN_TEMPDB = OFF, IGNORE_DUP_KEY = OFF, DROP_EXISTING = OFF, ONLINE = OFF, ALLOW_ROW_LOCKS = ON, ALLOW_PAGE_LOCKS = ON, OPTIMIZE_FOR_SEQUENTIAL_KEY = OFF) ON [PRIMARY]
GO
/****** Object:  Index [IX_salon_languages_language_id]    Script Date: 21/11/2026 01:38:05 م ******/
CREATE NONCLUSTERED INDEX [IX_salon_languages_language_id] ON [dbo].[salon_languages]
(
	[language_id] ASC
)WITH (PAD_INDEX = OFF, STATISTICS_NORECOMPUTE = OFF, SORT_IN_TEMPDB = OFF, DROP_EXISTING = OFF, ONLINE = OFF, ALLOW_ROW_LOCKS = ON, ALLOW_PAGE_LOCKS = ON, OPTIMIZE_FOR_SEQUENTIAL_KEY = OFF) ON [PRIMARY]
GO
/****** Object:  Index [IX_salon_module_entitlements_module_id]    Script Date: 21/11/2026 01:38:05 م ******/
CREATE NONCLUSTERED INDEX [IX_salon_module_entitlements_module_id] ON [dbo].[salon_module_entitlements]
(
	[module_id] ASC
)WITH (PAD_INDEX = OFF, STATISTICS_NORECOMPUTE = OFF, SORT_IN_TEMPDB = OFF, DROP_EXISTING = OFF, ONLINE = OFF, ALLOW_ROW_LOCKS = ON, ALLOW_PAGE_LOCKS = ON, OPTIMIZE_FOR_SEQUENTIAL_KEY = OFF) ON [PRIMARY]
GO
/****** Object:  Index [IX_salon_module_entitlements_salon_id_module_id]    Script Date: 21/11/2026 01:38:05 م ******/
CREATE UNIQUE NONCLUSTERED INDEX [IX_salon_module_entitlements_salon_id_module_id] ON [dbo].[salon_module_entitlements]
(
	[salon_id] ASC,
	[module_id] ASC
)WITH (PAD_INDEX = OFF, STATISTICS_NORECOMPUTE = OFF, SORT_IN_TEMPDB = OFF, IGNORE_DUP_KEY = OFF, DROP_EXISTING = OFF, ONLINE = OFF, ALLOW_ROW_LOCKS = ON, ALLOW_PAGE_LOCKS = ON, OPTIMIZE_FOR_SEQUENTIAL_KEY = OFF) ON [PRIMARY]
GO
/****** Object:  Index [IX_salon_module_settings_module_id]    Script Date: 21/11/2026 01:38:05 م ******/
CREATE NONCLUSTERED INDEX [IX_salon_module_settings_module_id] ON [dbo].[salon_module_settings]
(
	[module_id] ASC
)WITH (PAD_INDEX = OFF, STATISTICS_NORECOMPUTE = OFF, SORT_IN_TEMPDB = OFF, DROP_EXISTING = OFF, ONLINE = OFF, ALLOW_ROW_LOCKS = ON, ALLOW_PAGE_LOCKS = ON, OPTIMIZE_FOR_SEQUENTIAL_KEY = OFF) ON [PRIMARY]
GO
/****** Object:  Index [IX_salon_module_settings_salon_id_module_id]    Script Date: 21/11/2026 01:38:05 م ******/
CREATE UNIQUE NONCLUSTERED INDEX [IX_salon_module_settings_salon_id_module_id] ON [dbo].[salon_module_settings]
(
	[salon_id] ASC,
	[module_id] ASC
)WITH (PAD_INDEX = OFF, STATISTICS_NORECOMPUTE = OFF, SORT_IN_TEMPDB = OFF, IGNORE_DUP_KEY = OFF, DROP_EXISTING = OFF, ONLINE = OFF, ALLOW_ROW_LOCKS = ON, ALLOW_PAGE_LOCKS = ON, OPTIMIZE_FOR_SEQUENTIAL_KEY = OFF) ON [PRIMARY]
GO
/****** Object:  Index [IX_salon_payment_methods_payment_method_id]    Script Date: 21/11/2026 01:38:05 م ******/
CREATE NONCLUSTERED INDEX [IX_salon_payment_methods_payment_method_id] ON [dbo].[salon_payment_methods]
(
	[payment_method_id] ASC
)WITH (PAD_INDEX = OFF, STATISTICS_NORECOMPUTE = OFF, SORT_IN_TEMPDB = OFF, DROP_EXISTING = OFF, ONLINE = OFF, ALLOW_ROW_LOCKS = ON, ALLOW_PAGE_LOCKS = ON, OPTIMIZE_FOR_SEQUENTIAL_KEY = OFF) ON [PRIMARY]
GO
/****** Object:  Index [IX_salon_payment_methods_salon_id_payment_method_id]    Script Date: 21/11/2026 01:38:05 م ******/
CREATE UNIQUE NONCLUSTERED INDEX [IX_salon_payment_methods_salon_id_payment_method_id] ON [dbo].[salon_payment_methods]
(
	[salon_id] ASC,
	[payment_method_id] ASC
)WITH (PAD_INDEX = OFF, STATISTICS_NORECOMPUTE = OFF, SORT_IN_TEMPDB = OFF, IGNORE_DUP_KEY = OFF, DROP_EXISTING = OFF, ONLINE = OFF, ALLOW_ROW_LOCKS = ON, ALLOW_PAGE_LOCKS = ON, OPTIMIZE_FOR_SEQUENTIAL_KEY = OFF) ON [PRIMARY]
GO
/****** Object:  Index [IX_salon_setting_values_salon_id_setting_definition_id]    Script Date: 21/11/2026 01:38:05 م ******/
CREATE UNIQUE NONCLUSTERED INDEX [IX_salon_setting_values_salon_id_setting_definition_id] ON [dbo].[salon_setting_values]
(
	[salon_id] ASC,
	[setting_definition_id] ASC
)WITH (PAD_INDEX = OFF, STATISTICS_NORECOMPUTE = OFF, SORT_IN_TEMPDB = OFF, IGNORE_DUP_KEY = OFF, DROP_EXISTING = OFF, ONLINE = OFF, ALLOW_ROW_LOCKS = ON, ALLOW_PAGE_LOCKS = ON, OPTIMIZE_FOR_SEQUENTIAL_KEY = OFF) ON [PRIMARY]
GO
/****** Object:  Index [IX_salon_setting_values_setting_definition_id]    Script Date: 21/11/2026 01:38:05 م ******/
CREATE NONCLUSTERED INDEX [IX_salon_setting_values_setting_definition_id] ON [dbo].[salon_setting_values]
(
	[setting_definition_id] ASC
)WITH (PAD_INDEX = OFF, STATISTICS_NORECOMPUTE = OFF, SORT_IN_TEMPDB = OFF, DROP_EXISTING = OFF, ONLINE = OFF, ALLOW_ROW_LOCKS = ON, ALLOW_PAGE_LOCKS = ON, OPTIMIZE_FOR_SEQUENTIAL_KEY = OFF) ON [PRIMARY]
GO
/****** Object:  Index [IX_salon_settings_salon_id]    Script Date: 21/11/2026 01:38:05 م ******/
CREATE UNIQUE NONCLUSTERED INDEX [IX_salon_settings_salon_id] ON [dbo].[salon_settings]
(
	[salon_id] ASC
)WITH (PAD_INDEX = OFF, STATISTICS_NORECOMPUTE = OFF, SORT_IN_TEMPDB = OFF, IGNORE_DUP_KEY = OFF, DROP_EXISTING = OFF, ONLINE = OFF, ALLOW_ROW_LOCKS = ON, ALLOW_PAGE_LOCKS = ON, OPTIMIZE_FOR_SEQUENTIAL_KEY = OFF) ON [PRIMARY]
GO
SET ANSI_PADDING ON
GO
/****** Object:  Index [IX_salons_code]    Script Date: 21/11/2026 01:38:05 م ******/
CREATE UNIQUE NONCLUSTERED INDEX [IX_salons_code] ON [dbo].[salons]
(
	[code] ASC
)WITH (PAD_INDEX = OFF, STATISTICS_NORECOMPUTE = OFF, SORT_IN_TEMPDB = OFF, IGNORE_DUP_KEY = OFF, DROP_EXISTING = OFF, ONLINE = OFF, ALLOW_ROW_LOCKS = ON, ALLOW_PAGE_LOCKS = ON, OPTIMIZE_FOR_SEQUENTIAL_KEY = OFF) ON [PRIMARY]
GO
/****** Object:  Index [IX_salons_country_profile_id]    Script Date: 21/11/2026 01:38:05 م ******/
CREATE NONCLUSTERED INDEX [IX_salons_country_profile_id] ON [dbo].[salons]
(
	[country_profile_id] ASC
)WITH (PAD_INDEX = OFF, STATISTICS_NORECOMPUTE = OFF, SORT_IN_TEMPDB = OFF, DROP_EXISTING = OFF, ONLINE = OFF, ALLOW_ROW_LOCKS = ON, ALLOW_PAGE_LOCKS = ON, OPTIMIZE_FOR_SEQUENTIAL_KEY = OFF) ON [PRIMARY]
GO
/****** Object:  Index [IX_salons_is_active_deleted_at_utc]    Script Date: 21/11/2026 01:38:05 م ******/
CREATE NONCLUSTERED INDEX [IX_salons_is_active_deleted_at_utc] ON [dbo].[salons]
(
	[is_active] ASC,
	[deleted_at_utc] ASC
)WITH (PAD_INDEX = OFF, STATISTICS_NORECOMPUTE = OFF, SORT_IN_TEMPDB = OFF, DROP_EXISTING = OFF, ONLINE = OFF, ALLOW_ROW_LOCKS = ON, ALLOW_PAGE_LOCKS = ON, OPTIMIZE_FOR_SEQUENTIAL_KEY = OFF) ON [PRIMARY]
GO
/****** Object:  Index [IX_service_categories_is_active_deleted_at_utc]    Script Date: 21/11/2026 01:38:05 م ******/
CREATE NONCLUSTERED INDEX [IX_service_categories_is_active_deleted_at_utc] ON [dbo].[service_categories]
(
	[is_active] ASC,
	[deleted_at_utc] ASC
)WITH (PAD_INDEX = OFF, STATISTICS_NORECOMPUTE = OFF, SORT_IN_TEMPDB = OFF, DROP_EXISTING = OFF, ONLINE = OFF, ALLOW_ROW_LOCKS = ON, ALLOW_PAGE_LOCKS = ON, OPTIMIZE_FOR_SEQUENTIAL_KEY = OFF) ON [PRIMARY]
GO
SET ANSI_PADDING ON
GO
/****** Object:  Index [IX_service_categories_salon_id_code]    Script Date: 21/11/2026 01:38:05 م ******/
CREATE UNIQUE NONCLUSTERED INDEX [IX_service_categories_salon_id_code] ON [dbo].[service_categories]
(
	[salon_id] ASC,
	[code] ASC
)
WHERE ([deleted_at_utc] IS NULL)
WITH (PAD_INDEX = OFF, STATISTICS_NORECOMPUTE = OFF, SORT_IN_TEMPDB = OFF, IGNORE_DUP_KEY = OFF, DROP_EXISTING = OFF, ONLINE = OFF, ALLOW_ROW_LOCKS = ON, ALLOW_PAGE_LOCKS = ON, OPTIMIZE_FOR_SEQUENTIAL_KEY = OFF) ON [PRIMARY]
GO
SET ANSI_PADDING ON
GO
/****** Object:  Index [IX_service_categories_salon_id_display_order_name_english]    Script Date: 21/11/2026 01:38:05 م ******/
CREATE NONCLUSTERED INDEX [IX_service_categories_salon_id_display_order_name_english] ON [dbo].[service_categories]
(
	[salon_id] ASC,
	[display_order] ASC,
	[name_english] ASC
)WITH (PAD_INDEX = OFF, STATISTICS_NORECOMPUTE = OFF, SORT_IN_TEMPDB = OFF, DROP_EXISTING = OFF, ONLINE = OFF, ALLOW_ROW_LOCKS = ON, ALLOW_PAGE_LOCKS = ON, OPTIMIZE_FOR_SEQUENTIAL_KEY = OFF) ON [PRIMARY]
GO
SET ANSI_PADDING ON
GO
/****** Object:  Index [IX_service_categories_salon_id_name_arabic]    Script Date: 21/11/2026 01:38:05 م ******/
CREATE UNIQUE NONCLUSTERED INDEX [IX_service_categories_salon_id_name_arabic] ON [dbo].[service_categories]
(
	[salon_id] ASC,
	[name_arabic] ASC
)
WHERE ([deleted_at_utc] IS NULL)
WITH (PAD_INDEX = OFF, STATISTICS_NORECOMPUTE = OFF, SORT_IN_TEMPDB = OFF, IGNORE_DUP_KEY = OFF, DROP_EXISTING = OFF, ONLINE = OFF, ALLOW_ROW_LOCKS = ON, ALLOW_PAGE_LOCKS = ON, OPTIMIZE_FOR_SEQUENTIAL_KEY = OFF) ON [PRIMARY]
GO
SET ANSI_PADDING ON
GO
/****** Object:  Index [IX_service_categories_salon_id_name_english]    Script Date: 21/11/2026 01:38:05 م ******/
CREATE UNIQUE NONCLUSTERED INDEX [IX_service_categories_salon_id_name_english] ON [dbo].[service_categories]
(
	[salon_id] ASC,
	[name_english] ASC
)
WHERE ([deleted_at_utc] IS NULL)
WITH (PAD_INDEX = OFF, STATISTICS_NORECOMPUTE = OFF, SORT_IN_TEMPDB = OFF, IGNORE_DUP_KEY = OFF, DROP_EXISTING = OFF, ONLINE = OFF, ALLOW_ROW_LOCKS = ON, ALLOW_PAGE_LOCKS = ON, OPTIMIZE_FOR_SEQUENTIAL_KEY = OFF) ON [PRIMARY]
GO
/****** Object:  Index [IX_service_package_items_is_active_deleted_at_utc]    Script Date: 21/11/2026 01:38:05 م ******/
CREATE NONCLUSTERED INDEX [IX_service_package_items_is_active_deleted_at_utc] ON [dbo].[service_package_items]
(
	[is_active] ASC,
	[deleted_at_utc] ASC
)WITH (PAD_INDEX = OFF, STATISTICS_NORECOMPUTE = OFF, SORT_IN_TEMPDB = OFF, DROP_EXISTING = OFF, ONLINE = OFF, ALLOW_ROW_LOCKS = ON, ALLOW_PAGE_LOCKS = ON, OPTIMIZE_FOR_SEQUENTIAL_KEY = OFF) ON [PRIMARY]
GO
/****** Object:  Index [IX_service_package_items_salon_id_service_package_id_display_order]    Script Date: 21/11/2026 01:38:05 م ******/
CREATE NONCLUSTERED INDEX [IX_service_package_items_salon_id_service_package_id_display_order] ON [dbo].[service_package_items]
(
	[salon_id] ASC,
	[service_package_id] ASC,
	[display_order] ASC
)WITH (PAD_INDEX = OFF, STATISTICS_NORECOMPUTE = OFF, SORT_IN_TEMPDB = OFF, DROP_EXISTING = OFF, ONLINE = OFF, ALLOW_ROW_LOCKS = ON, ALLOW_PAGE_LOCKS = ON, OPTIMIZE_FOR_SEQUENTIAL_KEY = OFF) ON [PRIMARY]
GO
/****** Object:  Index [IX_service_package_items_salon_id_service_package_id_service_id]    Script Date: 21/11/2026 01:38:05 م ******/
CREATE UNIQUE NONCLUSTERED INDEX [IX_service_package_items_salon_id_service_package_id_service_id] ON [dbo].[service_package_items]
(
	[salon_id] ASC,
	[service_package_id] ASC,
	[service_id] ASC
)
WHERE ([deleted_at_utc] IS NULL)
WITH (PAD_INDEX = OFF, STATISTICS_NORECOMPUTE = OFF, SORT_IN_TEMPDB = OFF, IGNORE_DUP_KEY = OFF, DROP_EXISTING = OFF, ONLINE = OFF, ALLOW_ROW_LOCKS = ON, ALLOW_PAGE_LOCKS = ON, OPTIMIZE_FOR_SEQUENTIAL_KEY = OFF) ON [PRIMARY]
GO
/****** Object:  Index [IX_service_package_items_service_id_salon_id]    Script Date: 21/11/2026 01:38:05 م ******/
CREATE NONCLUSTERED INDEX [IX_service_package_items_service_id_salon_id] ON [dbo].[service_package_items]
(
	[service_id] ASC,
	[salon_id] ASC
)WITH (PAD_INDEX = OFF, STATISTICS_NORECOMPUTE = OFF, SORT_IN_TEMPDB = OFF, DROP_EXISTING = OFF, ONLINE = OFF, ALLOW_ROW_LOCKS = ON, ALLOW_PAGE_LOCKS = ON, OPTIMIZE_FOR_SEQUENTIAL_KEY = OFF) ON [PRIMARY]
GO
/****** Object:  Index [IX_service_package_items_service_package_id_salon_id]    Script Date: 21/11/2026 01:38:05 م ******/
CREATE NONCLUSTERED INDEX [IX_service_package_items_service_package_id_salon_id] ON [dbo].[service_package_items]
(
	[service_package_id] ASC,
	[salon_id] ASC
)WITH (PAD_INDEX = OFF, STATISTICS_NORECOMPUTE = OFF, SORT_IN_TEMPDB = OFF, DROP_EXISTING = OFF, ONLINE = OFF, ALLOW_ROW_LOCKS = ON, ALLOW_PAGE_LOCKS = ON, OPTIMIZE_FOR_SEQUENTIAL_KEY = OFF) ON [PRIMARY]
GO
/****** Object:  Index [IX_service_packages_is_active_deleted_at_utc]    Script Date: 21/11/2026 01:38:05 م ******/
CREATE NONCLUSTERED INDEX [IX_service_packages_is_active_deleted_at_utc] ON [dbo].[service_packages]
(
	[is_active] ASC,
	[deleted_at_utc] ASC
)WITH (PAD_INDEX = OFF, STATISTICS_NORECOMPUTE = OFF, SORT_IN_TEMPDB = OFF, DROP_EXISTING = OFF, ONLINE = OFF, ALLOW_ROW_LOCKS = ON, ALLOW_PAGE_LOCKS = ON, OPTIMIZE_FOR_SEQUENTIAL_KEY = OFF) ON [PRIMARY]
GO
SET ANSI_PADDING ON
GO
/****** Object:  Index [IX_service_packages_salon_id_code]    Script Date: 21/11/2026 01:38:05 م ******/
CREATE UNIQUE NONCLUSTERED INDEX [IX_service_packages_salon_id_code] ON [dbo].[service_packages]
(
	[salon_id] ASC,
	[code] ASC
)
WHERE ([deleted_at_utc] IS NULL)
WITH (PAD_INDEX = OFF, STATISTICS_NORECOMPUTE = OFF, SORT_IN_TEMPDB = OFF, IGNORE_DUP_KEY = OFF, DROP_EXISTING = OFF, ONLINE = OFF, ALLOW_ROW_LOCKS = ON, ALLOW_PAGE_LOCKS = ON, OPTIMIZE_FOR_SEQUENTIAL_KEY = OFF) ON [PRIMARY]
GO
SET ANSI_PADDING ON
GO
/****** Object:  Index [IX_service_packages_salon_id_display_order_name_english]    Script Date: 21/11/2026 01:38:05 م ******/
CREATE NONCLUSTERED INDEX [IX_service_packages_salon_id_display_order_name_english] ON [dbo].[service_packages]
(
	[salon_id] ASC,
	[display_order] ASC,
	[name_english] ASC
)WITH (PAD_INDEX = OFF, STATISTICS_NORECOMPUTE = OFF, SORT_IN_TEMPDB = OFF, DROP_EXISTING = OFF, ONLINE = OFF, ALLOW_ROW_LOCKS = ON, ALLOW_PAGE_LOCKS = ON, OPTIMIZE_FOR_SEQUENTIAL_KEY = OFF) ON [PRIMARY]
GO
/****** Object:  Index [IX_services_is_active_deleted_at_utc]    Script Date: 21/11/2026 01:38:05 م ******/
CREATE NONCLUSTERED INDEX [IX_services_is_active_deleted_at_utc] ON [dbo].[services]
(
	[is_active] ASC,
	[deleted_at_utc] ASC
)WITH (PAD_INDEX = OFF, STATISTICS_NORECOMPUTE = OFF, SORT_IN_TEMPDB = OFF, DROP_EXISTING = OFF, ONLINE = OFF, ALLOW_ROW_LOCKS = ON, ALLOW_PAGE_LOCKS = ON, OPTIMIZE_FOR_SEQUENTIAL_KEY = OFF) ON [PRIMARY]
GO
SET ANSI_PADDING ON
GO
/****** Object:  Index [IX_services_salon_id_code]    Script Date: 21/11/2026 01:38:05 م ******/
CREATE UNIQUE NONCLUSTERED INDEX [IX_services_salon_id_code] ON [dbo].[services]
(
	[salon_id] ASC,
	[code] ASC
)
WHERE ([deleted_at_utc] IS NULL)
WITH (PAD_INDEX = OFF, STATISTICS_NORECOMPUTE = OFF, SORT_IN_TEMPDB = OFF, IGNORE_DUP_KEY = OFF, DROP_EXISTING = OFF, ONLINE = OFF, ALLOW_ROW_LOCKS = ON, ALLOW_PAGE_LOCKS = ON, OPTIMIZE_FOR_SEQUENTIAL_KEY = OFF) ON [PRIMARY]
GO
SET ANSI_PADDING ON
GO
/****** Object:  Index [IX_services_salon_id_service_category_id_display_order_name_english]    Script Date: 21/11/2026 01:38:05 م ******/
CREATE NONCLUSTERED INDEX [IX_services_salon_id_service_category_id_display_order_name_english] ON [dbo].[services]
(
	[salon_id] ASC,
	[service_category_id] ASC,
	[display_order] ASC,
	[name_english] ASC
)WITH (PAD_INDEX = OFF, STATISTICS_NORECOMPUTE = OFF, SORT_IN_TEMPDB = OFF, DROP_EXISTING = OFF, ONLINE = OFF, ALLOW_ROW_LOCKS = ON, ALLOW_PAGE_LOCKS = ON, OPTIMIZE_FOR_SEQUENTIAL_KEY = OFF) ON [PRIMARY]
GO
/****** Object:  Index [IX_services_service_category_id_salon_id]    Script Date: 21/11/2026 01:38:05 م ******/
CREATE NONCLUSTERED INDEX [IX_services_service_category_id_salon_id] ON [dbo].[services]
(
	[service_category_id] ASC,
	[salon_id] ASC
)WITH (PAD_INDEX = OFF, STATISTICS_NORECOMPUTE = OFF, SORT_IN_TEMPDB = OFF, DROP_EXISTING = OFF, ONLINE = OFF, ALLOW_ROW_LOCKS = ON, ALLOW_PAGE_LOCKS = ON, OPTIMIZE_FOR_SEQUENTIAL_KEY = OFF) ON [PRIMARY]
GO
/****** Object:  Index [IX_setting_change_history_salon_id_branch_id_created_at_utc]    Script Date: 21/11/2026 01:38:05 م ******/
CREATE NONCLUSTERED INDEX [IX_setting_change_history_salon_id_branch_id_created_at_utc] ON [dbo].[setting_change_history]
(
	[salon_id] ASC,
	[branch_id] ASC,
	[created_at_utc] ASC
)WITH (PAD_INDEX = OFF, STATISTICS_NORECOMPUTE = OFF, SORT_IN_TEMPDB = OFF, DROP_EXISTING = OFF, ONLINE = OFF, ALLOW_ROW_LOCKS = ON, ALLOW_PAGE_LOCKS = ON, OPTIMIZE_FOR_SEQUENTIAL_KEY = OFF) ON [PRIMARY]
GO
/****** Object:  Index [IX_setting_definitions_is_active_deleted_at_utc]    Script Date: 21/11/2026 01:38:05 م ******/
CREATE NONCLUSTERED INDEX [IX_setting_definitions_is_active_deleted_at_utc] ON [dbo].[setting_definitions]
(
	[is_active] ASC,
	[deleted_at_utc] ASC
)WITH (PAD_INDEX = OFF, STATISTICS_NORECOMPUTE = OFF, SORT_IN_TEMPDB = OFF, DROP_EXISTING = OFF, ONLINE = OFF, ALLOW_ROW_LOCKS = ON, ALLOW_PAGE_LOCKS = ON, OPTIMIZE_FOR_SEQUENTIAL_KEY = OFF) ON [PRIMARY]
GO
SET ANSI_PADDING ON
GO
/****** Object:  Index [IX_setting_definitions_key]    Script Date: 21/11/2026 01:38:05 م ******/
CREATE UNIQUE NONCLUSTERED INDEX [IX_setting_definitions_key] ON [dbo].[setting_definitions]
(
	[key] ASC
)WITH (PAD_INDEX = OFF, STATISTICS_NORECOMPUTE = OFF, SORT_IN_TEMPDB = OFF, IGNORE_DUP_KEY = OFF, DROP_EXISTING = OFF, ONLINE = OFF, ALLOW_ROW_LOCKS = ON, ALLOW_PAGE_LOCKS = ON, OPTIMIZE_FOR_SEQUENTIAL_KEY = OFF) ON [PRIMARY]
GO
/****** Object:  Index [IX_stock_movements_branch_id_salon_id]    Script Date: 21/11/2026 01:38:05 م ******/
CREATE NONCLUSTERED INDEX [IX_stock_movements_branch_id_salon_id] ON [dbo].[stock_movements]
(
	[branch_id] ASC,
	[salon_id] ASC
)WITH (PAD_INDEX = OFF, STATISTICS_NORECOMPUTE = OFF, SORT_IN_TEMPDB = OFF, DROP_EXISTING = OFF, ONLINE = OFF, ALLOW_ROW_LOCKS = ON, ALLOW_PAGE_LOCKS = ON, OPTIMIZE_FOR_SEQUENTIAL_KEY = OFF) ON [PRIMARY]
GO
/****** Object:  Index [IX_stock_movements_product_id_salon_id]    Script Date: 21/11/2026 01:38:05 م ******/
CREATE NONCLUSTERED INDEX [IX_stock_movements_product_id_salon_id] ON [dbo].[stock_movements]
(
	[product_id] ASC,
	[salon_id] ASC
)WITH (PAD_INDEX = OFF, STATISTICS_NORECOMPUTE = OFF, SORT_IN_TEMPDB = OFF, DROP_EXISTING = OFF, ONLINE = OFF, ALLOW_ROW_LOCKS = ON, ALLOW_PAGE_LOCKS = ON, OPTIMIZE_FOR_SEQUENTIAL_KEY = OFF) ON [PRIMARY]
GO
/****** Object:  Index [IX_stock_movements_salon_id_branch_id_product_id_occurred_at_utc]    Script Date: 21/11/2026 01:38:05 م ******/
CREATE NONCLUSTERED INDEX [IX_stock_movements_salon_id_branch_id_product_id_occurred_at_utc] ON [dbo].[stock_movements]
(
	[salon_id] ASC,
	[branch_id] ASC,
	[product_id] ASC,
	[occurred_at_utc] ASC
)WITH (PAD_INDEX = OFF, STATISTICS_NORECOMPUTE = OFF, SORT_IN_TEMPDB = OFF, DROP_EXISTING = OFF, ONLINE = OFF, ALLOW_ROW_LOCKS = ON, ALLOW_PAGE_LOCKS = ON, OPTIMIZE_FOR_SEQUENTIAL_KEY = OFF) ON [PRIMARY]
GO
/****** Object:  Index [IX_stock_movements_salon_id_stock_transaction_id_product_id]    Script Date: 21/11/2026 01:38:05 م ******/
CREATE UNIQUE NONCLUSTERED INDEX [IX_stock_movements_salon_id_stock_transaction_id_product_id] ON [dbo].[stock_movements]
(
	[salon_id] ASC,
	[stock_transaction_id] ASC,
	[product_id] ASC
)WITH (PAD_INDEX = OFF, STATISTICS_NORECOMPUTE = OFF, SORT_IN_TEMPDB = OFF, IGNORE_DUP_KEY = OFF, DROP_EXISTING = OFF, ONLINE = OFF, ALLOW_ROW_LOCKS = ON, ALLOW_PAGE_LOCKS = ON, OPTIMIZE_FOR_SEQUENTIAL_KEY = OFF) ON [PRIMARY]
GO
/****** Object:  Index [IX_stock_movements_stock_transaction_id_salon_id_branch_id]    Script Date: 21/11/2026 01:38:05 م ******/
CREATE NONCLUSTERED INDEX [IX_stock_movements_stock_transaction_id_salon_id_branch_id] ON [dbo].[stock_movements]
(
	[stock_transaction_id] ASC,
	[salon_id] ASC,
	[branch_id] ASC
)WITH (PAD_INDEX = OFF, STATISTICS_NORECOMPUTE = OFF, SORT_IN_TEMPDB = OFF, DROP_EXISTING = OFF, ONLINE = OFF, ALLOW_ROW_LOCKS = ON, ALLOW_PAGE_LOCKS = ON, OPTIMIZE_FOR_SEQUENTIAL_KEY = OFF) ON [PRIMARY]
GO
/****** Object:  Index [IX_stock_transactions_branch_id_salon_id]    Script Date: 21/11/2026 01:38:05 م ******/
CREATE NONCLUSTERED INDEX [IX_stock_transactions_branch_id_salon_id] ON [dbo].[stock_transactions]
(
	[branch_id] ASC,
	[salon_id] ASC
)WITH (PAD_INDEX = OFF, STATISTICS_NORECOMPUTE = OFF, SORT_IN_TEMPDB = OFF, DROP_EXISTING = OFF, ONLINE = OFF, ALLOW_ROW_LOCKS = ON, ALLOW_PAGE_LOCKS = ON, OPTIMIZE_FOR_SEQUENTIAL_KEY = OFF) ON [PRIMARY]
GO
/****** Object:  Index [IX_stock_transactions_reverses_transaction_id_salon_id_branch_id]    Script Date: 21/11/2026 01:38:05 م ******/
CREATE NONCLUSTERED INDEX [IX_stock_transactions_reverses_transaction_id_salon_id_branch_id] ON [dbo].[stock_transactions]
(
	[reverses_transaction_id] ASC,
	[salon_id] ASC,
	[branch_id] ASC
)WITH (PAD_INDEX = OFF, STATISTICS_NORECOMPUTE = OFF, SORT_IN_TEMPDB = OFF, DROP_EXISTING = OFF, ONLINE = OFF, ALLOW_ROW_LOCKS = ON, ALLOW_PAGE_LOCKS = ON, OPTIMIZE_FOR_SEQUENTIAL_KEY = OFF) ON [PRIMARY]
GO
SET ANSI_PADDING ON
GO
/****** Object:  Index [IX_stock_transactions_salon_id_branch_id_local_business_date_transaction_type]    Script Date: 21/11/2026 01:38:05 م ******/
CREATE NONCLUSTERED INDEX [IX_stock_transactions_salon_id_branch_id_local_business_date_transaction_type] ON [dbo].[stock_transactions]
(
	[salon_id] ASC,
	[branch_id] ASC,
	[local_business_date] ASC,
	[transaction_type] ASC
)WITH (PAD_INDEX = OFF, STATISTICS_NORECOMPUTE = OFF, SORT_IN_TEMPDB = OFF, DROP_EXISTING = OFF, ONLINE = OFF, ALLOW_ROW_LOCKS = ON, ALLOW_PAGE_LOCKS = ON, OPTIMIZE_FOR_SEQUENTIAL_KEY = OFF) ON [PRIMARY]
GO
SET ANSI_PADDING ON
GO
/****** Object:  Index [IX_stock_transactions_salon_id_idempotency_key]    Script Date: 21/11/2026 01:38:05 م ******/
CREATE UNIQUE NONCLUSTERED INDEX [IX_stock_transactions_salon_id_idempotency_key] ON [dbo].[stock_transactions]
(
	[salon_id] ASC,
	[idempotency_key] ASC
)
WHERE ([idempotency_key] IS NOT NULL)
WITH (PAD_INDEX = OFF, STATISTICS_NORECOMPUTE = OFF, SORT_IN_TEMPDB = OFF, IGNORE_DUP_KEY = OFF, DROP_EXISTING = OFF, ONLINE = OFF, ALLOW_ROW_LOCKS = ON, ALLOW_PAGE_LOCKS = ON, OPTIMIZE_FOR_SEQUENTIAL_KEY = OFF) ON [PRIMARY]
GO
/****** Object:  Index [IX_stock_transactions_salon_id_reverses_transaction_id]    Script Date: 21/11/2026 01:38:05 م ******/
CREATE UNIQUE NONCLUSTERED INDEX [IX_stock_transactions_salon_id_reverses_transaction_id] ON [dbo].[stock_transactions]
(
	[salon_id] ASC,
	[reverses_transaction_id] ASC
)
WHERE ([reverses_transaction_id] IS NOT NULL)
WITH (PAD_INDEX = OFF, STATISTICS_NORECOMPUTE = OFF, SORT_IN_TEMPDB = OFF, IGNORE_DUP_KEY = OFF, DROP_EXISTING = OFF, ONLINE = OFF, ALLOW_ROW_LOCKS = ON, ALLOW_PAGE_LOCKS = ON, OPTIMIZE_FOR_SEQUENTIAL_KEY = OFF) ON [PRIMARY]
GO
SET ANSI_PADDING ON
GO
/****** Object:  Index [IX_stock_transactions_salon_id_transaction_number]    Script Date: 21/11/2026 01:38:05 م ******/
CREATE UNIQUE NONCLUSTERED INDEX [IX_stock_transactions_salon_id_transaction_number] ON [dbo].[stock_transactions]
(
	[salon_id] ASC,
	[transaction_number] ASC
)WITH (PAD_INDEX = OFF, STATISTICS_NORECOMPUTE = OFF, SORT_IN_TEMPDB = OFF, IGNORE_DUP_KEY = OFF, DROP_EXISTING = OFF, ONLINE = OFF, ALLOW_ROW_LOCKS = ON, ALLOW_PAGE_LOCKS = ON, OPTIMIZE_FOR_SEQUENTIAL_KEY = OFF) ON [PRIMARY]
GO
SET ANSI_PADDING ON
GO
/****** Object:  Index [IX_stock_transactions_salon_id_transaction_type_source_reference_type_source_reference_id]    Script Date: 21/11/2026 01:38:05 م ******/
CREATE UNIQUE NONCLUSTERED INDEX [IX_stock_transactions_salon_id_transaction_type_source_reference_type_source_reference_id] ON [dbo].[stock_transactions]
(
	[salon_id] ASC,
	[transaction_type] ASC,
	[source_reference_type] ASC,
	[source_reference_id] ASC
)
WHERE ([source_reference_id] IS NOT NULL)
WITH (PAD_INDEX = OFF, STATISTICS_NORECOMPUTE = OFF, SORT_IN_TEMPDB = OFF, IGNORE_DUP_KEY = OFF, DROP_EXISTING = OFF, ONLINE = OFF, ALLOW_ROW_LOCKS = ON, ALLOW_PAGE_LOCKS = ON, OPTIMIZE_FOR_SEQUENTIAL_KEY = OFF) ON [PRIMARY]
GO
/****** Object:  Index [IX_suppliers_is_active_deleted_at_utc]    Script Date: 21/11/2026 01:38:05 م ******/
CREATE NONCLUSTERED INDEX [IX_suppliers_is_active_deleted_at_utc] ON [dbo].[suppliers]
(
	[is_active] ASC,
	[deleted_at_utc] ASC
)WITH (PAD_INDEX = OFF, STATISTICS_NORECOMPUTE = OFF, SORT_IN_TEMPDB = OFF, DROP_EXISTING = OFF, ONLINE = OFF, ALLOW_ROW_LOCKS = ON, ALLOW_PAGE_LOCKS = ON, OPTIMIZE_FOR_SEQUENTIAL_KEY = OFF) ON [PRIMARY]
GO
SET ANSI_PADDING ON
GO
/****** Object:  Index [IX_suppliers_salon_id_code]    Script Date: 21/11/2026 01:38:05 م ******/
CREATE UNIQUE NONCLUSTERED INDEX [IX_suppliers_salon_id_code] ON [dbo].[suppliers]
(
	[salon_id] ASC,
	[code] ASC
)
WHERE ([deleted_at_utc] IS NULL)
WITH (PAD_INDEX = OFF, STATISTICS_NORECOMPUTE = OFF, SORT_IN_TEMPDB = OFF, IGNORE_DUP_KEY = OFF, DROP_EXISTING = OFF, ONLINE = OFF, ALLOW_ROW_LOCKS = ON, ALLOW_PAGE_LOCKS = ON, OPTIMIZE_FOR_SEQUENTIAL_KEY = OFF) ON [PRIMARY]
GO
SET ANSI_PADDING ON
GO
/****** Object:  Index [IX_suppliers_salon_id_email_normalized]    Script Date: 21/11/2026 01:38:05 م ******/
CREATE UNIQUE NONCLUSTERED INDEX [IX_suppliers_salon_id_email_normalized] ON [dbo].[suppliers]
(
	[salon_id] ASC,
	[email_normalized] ASC
)
WHERE ([email_normalized] IS NOT NULL AND [deleted_at_utc] IS NULL)
WITH (PAD_INDEX = OFF, STATISTICS_NORECOMPUTE = OFF, SORT_IN_TEMPDB = OFF, IGNORE_DUP_KEY = OFF, DROP_EXISTING = OFF, ONLINE = OFF, ALLOW_ROW_LOCKS = ON, ALLOW_PAGE_LOCKS = ON, OPTIMIZE_FOR_SEQUENTIAL_KEY = OFF) ON [PRIMARY]
GO
SET ANSI_PADDING ON
GO
/****** Object:  Index [IX_suppliers_salon_id_mobile_normalized]    Script Date: 21/11/2026 01:38:05 م ******/
CREATE UNIQUE NONCLUSTERED INDEX [IX_suppliers_salon_id_mobile_normalized] ON [dbo].[suppliers]
(
	[salon_id] ASC,
	[mobile_normalized] ASC
)
WHERE ([mobile_normalized] IS NOT NULL AND [deleted_at_utc] IS NULL)
WITH (PAD_INDEX = OFF, STATISTICS_NORECOMPUTE = OFF, SORT_IN_TEMPDB = OFF, IGNORE_DUP_KEY = OFF, DROP_EXISTING = OFF, ONLINE = OFF, ALLOW_ROW_LOCKS = ON, ALLOW_PAGE_LOCKS = ON, OPTIMIZE_FOR_SEQUENTIAL_KEY = OFF) ON [PRIMARY]
GO
SET ANSI_PADDING ON
GO
/****** Object:  Index [IX_suppliers_salon_id_name_english]    Script Date: 21/11/2026 01:38:05 م ******/
CREATE NONCLUSTERED INDEX [IX_suppliers_salon_id_name_english] ON [dbo].[suppliers]
(
	[salon_id] ASC,
	[name_english] ASC
)WITH (PAD_INDEX = OFF, STATISTICS_NORECOMPUTE = OFF, SORT_IN_TEMPDB = OFF, DROP_EXISTING = OFF, ONLINE = OFF, ALLOW_ROW_LOCKS = ON, ALLOW_PAGE_LOCKS = ON, OPTIMIZE_FOR_SEQUENTIAL_KEY = OFF) ON [PRIMARY]
GO
SET ANSI_PADDING ON
GO
/****** Object:  Index [IX_suppliers_salon_id_tax_registration_number]    Script Date: 21/11/2026 01:38:05 م ******/
CREATE UNIQUE NONCLUSTERED INDEX [IX_suppliers_salon_id_tax_registration_number] ON [dbo].[suppliers]
(
	[salon_id] ASC,
	[tax_registration_number] ASC
)
WHERE ([tax_registration_number] IS NOT NULL AND [deleted_at_utc] IS NULL)
WITH (PAD_INDEX = OFF, STATISTICS_NORECOMPUTE = OFF, SORT_IN_TEMPDB = OFF, IGNORE_DUP_KEY = OFF, DROP_EXISTING = OFF, ONLINE = OFF, ALLOW_ROW_LOCKS = ON, ALLOW_PAGE_LOCKS = ON, OPTIMIZE_FOR_SEQUENTIAL_KEY = OFF) ON [PRIMARY]
GO
/****** Object:  Index [IX_tax_components_is_active_deleted_at_utc]    Script Date: 21/11/2026 01:38:05 م ******/
CREATE NONCLUSTERED INDEX [IX_tax_components_is_active_deleted_at_utc] ON [dbo].[tax_components]
(
	[is_active] ASC,
	[deleted_at_utc] ASC
)WITH (PAD_INDEX = OFF, STATISTICS_NORECOMPUTE = OFF, SORT_IN_TEMPDB = OFF, DROP_EXISTING = OFF, ONLINE = OFF, ALLOW_ROW_LOCKS = ON, ALLOW_PAGE_LOCKS = ON, OPTIMIZE_FOR_SEQUENTIAL_KEY = OFF) ON [PRIMARY]
GO
SET ANSI_PADDING ON
GO
/****** Object:  Index [IX_tax_components_tax_scheme_id_code]    Script Date: 21/11/2026 01:38:05 م ******/
CREATE UNIQUE NONCLUSTERED INDEX [IX_tax_components_tax_scheme_id_code] ON [dbo].[tax_components]
(
	[tax_scheme_id] ASC,
	[code] ASC
)WITH (PAD_INDEX = OFF, STATISTICS_NORECOMPUTE = OFF, SORT_IN_TEMPDB = OFF, IGNORE_DUP_KEY = OFF, DROP_EXISTING = OFF, ONLINE = OFF, ALLOW_ROW_LOCKS = ON, ALLOW_PAGE_LOCKS = ON, OPTIMIZE_FOR_SEQUENTIAL_KEY = OFF) ON [PRIMARY]
GO
/****** Object:  Index [IX_tax_rates_branch_id]    Script Date: 21/11/2026 01:38:05 م ******/
CREATE NONCLUSTERED INDEX [IX_tax_rates_branch_id] ON [dbo].[tax_rates]
(
	[branch_id] ASC
)WITH (PAD_INDEX = OFF, STATISTICS_NORECOMPUTE = OFF, SORT_IN_TEMPDB = OFF, DROP_EXISTING = OFF, ONLINE = OFF, ALLOW_ROW_LOCKS = ON, ALLOW_PAGE_LOCKS = ON, OPTIMIZE_FOR_SEQUENTIAL_KEY = OFF) ON [PRIMARY]
GO
SET ANSI_PADDING ON
GO
/****** Object:  Index [IX_tax_rates_tax_component_id_scope_type_scope_id_effective_from]    Script Date: 21/11/2026 01:38:05 م ******/
CREATE UNIQUE NONCLUSTERED INDEX [IX_tax_rates_tax_component_id_scope_type_scope_id_effective_from] ON [dbo].[tax_rates]
(
	[tax_component_id] ASC,
	[scope_type] ASC,
	[scope_id] ASC,
	[effective_from] ASC
)WITH (PAD_INDEX = OFF, STATISTICS_NORECOMPUTE = OFF, SORT_IN_TEMPDB = OFF, IGNORE_DUP_KEY = OFF, DROP_EXISTING = OFF, ONLINE = OFF, ALLOW_ROW_LOCKS = ON, ALLOW_PAGE_LOCKS = ON, OPTIMIZE_FOR_SEQUENTIAL_KEY = OFF) ON [PRIMARY]
GO
/****** Object:  Index [IX_tax_schemes_is_active_deleted_at_utc]    Script Date: 21/11/2026 01:38:05 م ******/
CREATE NONCLUSTERED INDEX [IX_tax_schemes_is_active_deleted_at_utc] ON [dbo].[tax_schemes]
(
	[is_active] ASC,
	[deleted_at_utc] ASC
)WITH (PAD_INDEX = OFF, STATISTICS_NORECOMPUTE = OFF, SORT_IN_TEMPDB = OFF, DROP_EXISTING = OFF, ONLINE = OFF, ALLOW_ROW_LOCKS = ON, ALLOW_PAGE_LOCKS = ON, OPTIMIZE_FOR_SEQUENTIAL_KEY = OFF) ON [PRIMARY]
GO
SET ANSI_PADDING ON
GO
/****** Object:  Index [IX_tax_schemes_salon_id_code]    Script Date: 21/11/2026 01:38:05 م ******/
CREATE UNIQUE NONCLUSTERED INDEX [IX_tax_schemes_salon_id_code] ON [dbo].[tax_schemes]
(
	[salon_id] ASC,
	[code] ASC
)WITH (PAD_INDEX = OFF, STATISTICS_NORECOMPUTE = OFF, SORT_IN_TEMPDB = OFF, IGNORE_DUP_KEY = OFF, DROP_EXISTING = OFF, ONLINE = OFF, ALLOW_ROW_LOCKS = ON, ALLOW_PAGE_LOCKS = ON, OPTIMIZE_FOR_SEQUENTIAL_KEY = OFF) ON [PRIMARY]
GO
/****** Object:  Index [IX_user_branch_access_branch_id_is_active]    Script Date: 21/11/2026 01:38:05 م ******/
CREATE NONCLUSTERED INDEX [IX_user_branch_access_branch_id_is_active] ON [dbo].[user_branch_access]
(
	[branch_id] ASC,
	[is_active] ASC
)WITH (PAD_INDEX = OFF, STATISTICS_NORECOMPUTE = OFF, SORT_IN_TEMPDB = OFF, DROP_EXISTING = OFF, ONLINE = OFF, ALLOW_ROW_LOCKS = ON, ALLOW_PAGE_LOCKS = ON, OPTIMIZE_FOR_SEQUENTIAL_KEY = OFF) ON [PRIMARY]
GO
/****** Object:  Index [IX_user_branch_access_user_id]    Script Date: 21/11/2026 01:38:05 م ******/
CREATE UNIQUE NONCLUSTERED INDEX [IX_user_branch_access_user_id] ON [dbo].[user_branch_access]
(
	[user_id] ASC
)
WHERE ([is_default]=(1) AND [is_active]=(1))
WITH (PAD_INDEX = OFF, STATISTICS_NORECOMPUTE = OFF, SORT_IN_TEMPDB = OFF, IGNORE_DUP_KEY = OFF, DROP_EXISTING = OFF, ONLINE = OFF, ALLOW_ROW_LOCKS = ON, ALLOW_PAGE_LOCKS = ON, OPTIMIZE_FOR_SEQUENTIAL_KEY = OFF) ON [PRIMARY]
GO
/****** Object:  Index [IX_user_role_assignments_branch_id_salon_id]    Script Date: 21/11/2026 01:38:05 م ******/
CREATE NONCLUSTERED INDEX [IX_user_role_assignments_branch_id_salon_id] ON [dbo].[user_role_assignments]
(
	[branch_id] ASC,
	[salon_id] ASC
)WITH (PAD_INDEX = OFF, STATISTICS_NORECOMPUTE = OFF, SORT_IN_TEMPDB = OFF, DROP_EXISTING = OFF, ONLINE = OFF, ALLOW_ROW_LOCKS = ON, ALLOW_PAGE_LOCKS = ON, OPTIMIZE_FOR_SEQUENTIAL_KEY = OFF) ON [PRIMARY]
GO
/****** Object:  Index [IX_user_role_assignments_role_id_salon_id]    Script Date: 21/11/2026 01:38:05 م ******/
CREATE NONCLUSTERED INDEX [IX_user_role_assignments_role_id_salon_id] ON [dbo].[user_role_assignments]
(
	[role_id] ASC,
	[salon_id] ASC
)WITH (PAD_INDEX = OFF, STATISTICS_NORECOMPUTE = OFF, SORT_IN_TEMPDB = OFF, DROP_EXISTING = OFF, ONLINE = OFF, ALLOW_ROW_LOCKS = ON, ALLOW_PAGE_LOCKS = ON, OPTIMIZE_FOR_SEQUENTIAL_KEY = OFF) ON [PRIMARY]
GO
/****** Object:  Index [IX_user_role_assignments_salon_id_branch_id_is_active]    Script Date: 21/11/2026 01:38:05 م ******/
CREATE NONCLUSTERED INDEX [IX_user_role_assignments_salon_id_branch_id_is_active] ON [dbo].[user_role_assignments]
(
	[salon_id] ASC,
	[branch_id] ASC,
	[is_active] ASC
)WITH (PAD_INDEX = OFF, STATISTICS_NORECOMPUTE = OFF, SORT_IN_TEMPDB = OFF, DROP_EXISTING = OFF, ONLINE = OFF, ALLOW_ROW_LOCKS = ON, ALLOW_PAGE_LOCKS = ON, OPTIMIZE_FOR_SEQUENTIAL_KEY = OFF) ON [PRIMARY]
GO
SET ANSI_PADDING ON
GO
/****** Object:  Index [IX_user_role_assignments_user_id_role_id_scope_type_scope_id]    Script Date: 21/11/2026 01:38:05 م ******/
CREATE UNIQUE NONCLUSTERED INDEX [IX_user_role_assignments_user_id_role_id_scope_type_scope_id] ON [dbo].[user_role_assignments]
(
	[user_id] ASC,
	[role_id] ASC,
	[scope_type] ASC,
	[scope_id] ASC
)WITH (PAD_INDEX = OFF, STATISTICS_NORECOMPUTE = OFF, SORT_IN_TEMPDB = OFF, IGNORE_DUP_KEY = OFF, DROP_EXISTING = OFF, ONLINE = OFF, ALLOW_ROW_LOCKS = ON, ALLOW_PAGE_LOCKS = ON, OPTIMIZE_FOR_SEQUENTIAL_KEY = OFF) ON [PRIMARY]
GO
/****** Object:  Index [IX_user_role_assignments_user_id_salon_id]    Script Date: 21/11/2026 01:38:05 م ******/
CREATE NONCLUSTERED INDEX [IX_user_role_assignments_user_id_salon_id] ON [dbo].[user_role_assignments]
(
	[user_id] ASC,
	[salon_id] ASC
)WITH (PAD_INDEX = OFF, STATISTICS_NORECOMPUTE = OFF, SORT_IN_TEMPDB = OFF, DROP_EXISTING = OFF, ONLINE = OFF, ALLOW_ROW_LOCKS = ON, ALLOW_PAGE_LOCKS = ON, OPTIMIZE_FOR_SEQUENTIAL_KEY = OFF) ON [PRIMARY]
GO
ALTER TABLE [dbo].[branch_service_id_map] ADD  CONSTRAINT [DF_branch_service_id_map_mapped_at_utc]  DEFAULT (sysutcdatetime()) FOR [mapped_at_utc]
GO
ALTER TABLE [dbo].[branches] ADD  DEFAULT ((1)) FOR [pos_no]
GO
ALTER TABLE [dbo].[employees] ADD  DEFAULT ((0)) FOR [target]
GO
ALTER TABLE [dbo].[invoice_lines_temp] ADD  DEFAULT (CONVERT([bigint],(1))) FOR [version_number]
GO
ALTER TABLE [dbo].[salon_invoices] ADD  DEFAULT ((1)) FOR [pos_no]
GO
ALTER TABLE [dbo].[app_users]  WITH CHECK ADD  CONSTRAINT [FK_app_users_employees_employee_id_salon_id] FOREIGN KEY([employee_id], [salon_id])
REFERENCES [dbo].[employees] ([id], [salon_id])
GO
ALTER TABLE [dbo].[app_users] CHECK CONSTRAINT [FK_app_users_employees_employee_id_salon_id]
GO
ALTER TABLE [dbo].[app_users]  WITH CHECK ADD  CONSTRAINT [FK_app_users_salons_salon_id] FOREIGN KEY([salon_id])
REFERENCES [dbo].[salons] ([id])
GO
ALTER TABLE [dbo].[app_users] CHECK CONSTRAINT [FK_app_users_salons_salon_id]
GO
ALTER TABLE [dbo].[appointment_service_employees]  WITH CHECK ADD  CONSTRAINT [FK_appointment_service_employees_appointment_services_appointment_service_id_salon_id] FOREIGN KEY([appointment_service_id], [salon_id])
REFERENCES [dbo].[appointment_services] ([id], [salon_id])
GO
ALTER TABLE [dbo].[appointment_service_employees] CHECK CONSTRAINT [FK_appointment_service_employees_appointment_services_appointment_service_id_salon_id]
GO
ALTER TABLE [dbo].[appointment_service_employees]  WITH CHECK ADD  CONSTRAINT [FK_appointment_service_employees_employees_employee_id_salon_id] FOREIGN KEY([employee_id], [salon_id])
REFERENCES [dbo].[employees] ([id], [salon_id])
GO
ALTER TABLE [dbo].[appointment_service_employees] CHECK CONSTRAINT [FK_appointment_service_employees_employees_employee_id_salon_id]
GO
ALTER TABLE [dbo].[appointment_services]  WITH CHECK ADD  CONSTRAINT [FK_appointment_services_appointments_appointment_id_salon_id] FOREIGN KEY([appointment_id], [salon_id])
REFERENCES [dbo].[appointments] ([id], [salon_id])
GO
ALTER TABLE [dbo].[appointment_services] CHECK CONSTRAINT [FK_appointment_services_appointments_appointment_id_salon_id]
GO
ALTER TABLE [dbo].[appointment_services]  WITH CHECK ADD  CONSTRAINT [FK_appointment_services_services_service_id_salon_id] FOREIGN KEY([service_id], [salon_id])
REFERENCES [dbo].[services] ([id], [salon_id])
GO
ALTER TABLE [dbo].[appointment_services] CHECK CONSTRAINT [FK_appointment_services_services_service_id_salon_id]
GO
ALTER TABLE [dbo].[appointment_status_history]  WITH CHECK ADD  CONSTRAINT [FK_appointment_status_history_appointments_appointment_id_salon_id] FOREIGN KEY([appointment_id], [salon_id])
REFERENCES [dbo].[appointments] ([id], [salon_id])
GO
ALTER TABLE [dbo].[appointment_status_history] CHECK CONSTRAINT [FK_appointment_status_history_appointments_appointment_id_salon_id]
GO
ALTER TABLE [dbo].[appointments]  WITH CHECK ADD  CONSTRAINT [FK_appointments_branches_branch_id_salon_id] FOREIGN KEY([branch_id], [salon_id])
REFERENCES [dbo].[branches] ([id], [salon_id])
GO
ALTER TABLE [dbo].[appointments] CHECK CONSTRAINT [FK_appointments_branches_branch_id_salon_id]
GO
ALTER TABLE [dbo].[appointments]  WITH CHECK ADD  CONSTRAINT [FK_appointments_customers_customer_id_salon_id] FOREIGN KEY([customer_id], [salon_id])
REFERENCES [dbo].[customers] ([id], [salon_id])
GO
ALTER TABLE [dbo].[appointments] CHECK CONSTRAINT [FK_appointments_customers_customer_id_salon_id]
GO
ALTER TABLE [dbo].[appointments]  WITH CHECK ADD  CONSTRAINT [FK_appointments_salons_salon_id] FOREIGN KEY([salon_id])
REFERENCES [dbo].[salons] ([id])
GO
ALTER TABLE [dbo].[appointments] CHECK CONSTRAINT [FK_appointments_salons_salon_id]
GO
ALTER TABLE [dbo].[attendance_records]  WITH CHECK ADD  CONSTRAINT [FK_attendance_records_branches_branch_id_salon_id] FOREIGN KEY([branch_id], [salon_id])
REFERENCES [dbo].[branches] ([id], [salon_id])
GO
ALTER TABLE [dbo].[attendance_records] CHECK CONSTRAINT [FK_attendance_records_branches_branch_id_salon_id]
GO
ALTER TABLE [dbo].[attendance_records]  WITH CHECK ADD  CONSTRAINT [FK_attendance_records_employees_employee_id_salon_id] FOREIGN KEY([employee_id], [salon_id])
REFERENCES [dbo].[employees] ([id], [salon_id])
GO
ALTER TABLE [dbo].[attendance_records] CHECK CONSTRAINT [FK_attendance_records_employees_employee_id_salon_id]
GO
ALTER TABLE [dbo].[branch_membership_plans]  WITH CHECK ADD  CONSTRAINT [FK_branch_membership_plans_branches_branch_id_salon_id] FOREIGN KEY([branch_id], [salon_id])
REFERENCES [dbo].[branches] ([id], [salon_id])
GO
ALTER TABLE [dbo].[branch_membership_plans] CHECK CONSTRAINT [FK_branch_membership_plans_branches_branch_id_salon_id]
GO
ALTER TABLE [dbo].[branch_membership_plans]  WITH CHECK ADD  CONSTRAINT [FK_branch_membership_plans_membership_plans_membership_plan_id_salon_id] FOREIGN KEY([membership_plan_id], [salon_id])
REFERENCES [dbo].[membership_plans] ([id], [salon_id])
GO
ALTER TABLE [dbo].[branch_membership_plans] CHECK CONSTRAINT [FK_branch_membership_plans_membership_plans_membership_plan_id_salon_id]
GO
ALTER TABLE [dbo].[branch_module_overrides]  WITH CHECK ADD  CONSTRAINT [FK_branch_module_overrides_branches_branch_id] FOREIGN KEY([branch_id])
REFERENCES [dbo].[branches] ([id])
ON DELETE CASCADE
GO
ALTER TABLE [dbo].[branch_module_overrides] CHECK CONSTRAINT [FK_branch_module_overrides_branches_branch_id]
GO
ALTER TABLE [dbo].[branch_module_overrides]  WITH CHECK ADD  CONSTRAINT [FK_branch_module_overrides_module_catalog_module_id] FOREIGN KEY([module_id])
REFERENCES [dbo].[module_catalog] ([id])
GO
ALTER TABLE [dbo].[branch_module_overrides] CHECK CONSTRAINT [FK_branch_module_overrides_module_catalog_module_id]
GO
ALTER TABLE [dbo].[branch_payment_method_overrides]  WITH CHECK ADD  CONSTRAINT [FK_branch_payment_method_overrides_branches_branch_id] FOREIGN KEY([branch_id])
REFERENCES [dbo].[branches] ([id])
ON DELETE CASCADE
GO
ALTER TABLE [dbo].[branch_payment_method_overrides] CHECK CONSTRAINT [FK_branch_payment_method_overrides_branches_branch_id]
GO
ALTER TABLE [dbo].[branch_payment_method_overrides]  WITH CHECK ADD  CONSTRAINT [FK_branch_payment_method_overrides_payment_method_catalog_payment_method_id] FOREIGN KEY([payment_method_id])
REFERENCES [dbo].[payment_method_catalog] ([id])
GO
ALTER TABLE [dbo].[branch_payment_method_overrides] CHECK CONSTRAINT [FK_branch_payment_method_overrides_payment_method_catalog_payment_method_id]
GO
ALTER TABLE [dbo].[branch_product_settings]  WITH CHECK ADD  CONSTRAINT [FK_branch_product_settings_branches_branch_id_salon_id] FOREIGN KEY([branch_id], [salon_id])
REFERENCES [dbo].[branches] ([id], [salon_id])
GO
ALTER TABLE [dbo].[branch_product_settings] CHECK CONSTRAINT [FK_branch_product_settings_branches_branch_id_salon_id]
GO
ALTER TABLE [dbo].[branch_product_settings]  WITH CHECK ADD  CONSTRAINT [FK_branch_product_settings_products_product_id_salon_id] FOREIGN KEY([product_id], [salon_id])
REFERENCES [dbo].[products] ([id], [salon_id])
GO
ALTER TABLE [dbo].[branch_product_settings] CHECK CONSTRAINT [FK_branch_product_settings_products_product_id_salon_id]
GO
ALTER TABLE [dbo].[branch_service_availability]  WITH CHECK ADD  CONSTRAINT [FK_branch_service_availability_branches_branch_id_salon_id] FOREIGN KEY([branch_id], [salon_id])
REFERENCES [dbo].[branches] ([id], [salon_id])
GO
ALTER TABLE [dbo].[branch_service_availability] CHECK CONSTRAINT [FK_branch_service_availability_branches_branch_id_salon_id]
GO
ALTER TABLE [dbo].[branch_service_availability]  WITH CHECK ADD  CONSTRAINT [FK_branch_service_availability_services_service_id_salon_id] FOREIGN KEY([service_id], [salon_id])
REFERENCES [dbo].[services] ([id], [salon_id])
GO
ALTER TABLE [dbo].[branch_service_availability] CHECK CONSTRAINT [FK_branch_service_availability_services_service_id_salon_id]
GO
ALTER TABLE [dbo].[branch_service_id_map]  WITH CHECK ADD  CONSTRAINT [FK_branch_service_id_map_branch] FOREIGN KEY([branch_id])
REFERENCES [dbo].[branches] ([id])
GO
ALTER TABLE [dbo].[branch_service_id_map] CHECK CONSTRAINT [FK_branch_service_id_map_branch]
GO
ALTER TABLE [dbo].[branch_service_id_map]  WITH CHECK ADD  CONSTRAINT [FK_branch_service_id_map_new_service] FOREIGN KEY([new_service_id])
REFERENCES [dbo].[services] ([id])
GO
ALTER TABLE [dbo].[branch_service_id_map] CHECK CONSTRAINT [FK_branch_service_id_map_new_service]
GO
ALTER TABLE [dbo].[branch_service_id_map]  WITH CHECK ADD  CONSTRAINT [FK_branch_service_id_map_old_service] FOREIGN KEY([old_service_id])
REFERENCES [dbo].[services] ([id])
GO
ALTER TABLE [dbo].[branch_service_id_map] CHECK CONSTRAINT [FK_branch_service_id_map_old_service]
GO
ALTER TABLE [dbo].[branch_service_packages]  WITH CHECK ADD  CONSTRAINT [FK_branch_service_packages_branches_branch_id_salon_id] FOREIGN KEY([branch_id], [salon_id])
REFERENCES [dbo].[branches] ([id], [salon_id])
GO
ALTER TABLE [dbo].[branch_service_packages] CHECK CONSTRAINT [FK_branch_service_packages_branches_branch_id_salon_id]
GO
ALTER TABLE [dbo].[branch_service_packages]  WITH CHECK ADD  CONSTRAINT [FK_branch_service_packages_service_packages_service_package_id_salon_id] FOREIGN KEY([service_package_id], [salon_id])
REFERENCES [dbo].[service_packages] ([id], [salon_id])
GO
ALTER TABLE [dbo].[branch_service_packages] CHECK CONSTRAINT [FK_branch_service_packages_service_packages_service_package_id_salon_id]
GO
ALTER TABLE [dbo].[branch_service_price_overrides]  WITH CHECK ADD  CONSTRAINT [FK_branch_service_price_overrides_branches_branch_id_salon_id] FOREIGN KEY([branch_id], [salon_id])
REFERENCES [dbo].[branches] ([id], [salon_id])
GO
ALTER TABLE [dbo].[branch_service_price_overrides] CHECK CONSTRAINT [FK_branch_service_price_overrides_branches_branch_id_salon_id]
GO
ALTER TABLE [dbo].[branch_service_price_overrides]  WITH CHECK ADD  CONSTRAINT [FK_branch_service_price_overrides_services_service_id_salon_id] FOREIGN KEY([service_id], [salon_id])
REFERENCES [dbo].[services] ([id], [salon_id])
GO
ALTER TABLE [dbo].[branch_service_price_overrides] CHECK CONSTRAINT [FK_branch_service_price_overrides_services_service_id_salon_id]
GO
ALTER TABLE [dbo].[branch_setting_values]  WITH CHECK ADD  CONSTRAINT [FK_branch_setting_values_branches_branch_id] FOREIGN KEY([branch_id])
REFERENCES [dbo].[branches] ([id])
ON DELETE CASCADE
GO
ALTER TABLE [dbo].[branch_setting_values] CHECK CONSTRAINT [FK_branch_setting_values_branches_branch_id]
GO
ALTER TABLE [dbo].[branch_setting_values]  WITH CHECK ADD  CONSTRAINT [FK_branch_setting_values_setting_definitions_setting_definition_id] FOREIGN KEY([setting_definition_id])
REFERENCES [dbo].[setting_definitions] ([id])
GO
ALTER TABLE [dbo].[branch_setting_values] CHECK CONSTRAINT [FK_branch_setting_values_setting_definitions_setting_definition_id]
GO
ALTER TABLE [dbo].[branch_settings]  WITH CHECK ADD  CONSTRAINT [FK_branch_settings_branches_branch_id] FOREIGN KEY([branch_id])
REFERENCES [dbo].[branches] ([id])
ON DELETE CASCADE
GO
ALTER TABLE [dbo].[branch_settings] CHECK CONSTRAINT [FK_branch_settings_branches_branch_id]
GO
ALTER TABLE [dbo].[branch_stock_balances]  WITH CHECK ADD  CONSTRAINT [FK_branch_stock_balances_branches_branch_id_salon_id] FOREIGN KEY([branch_id], [salon_id])
REFERENCES [dbo].[branches] ([id], [salon_id])
GO
ALTER TABLE [dbo].[branch_stock_balances] CHECK CONSTRAINT [FK_branch_stock_balances_branches_branch_id_salon_id]
GO
ALTER TABLE [dbo].[branch_stock_balances]  WITH CHECK ADD  CONSTRAINT [FK_branch_stock_balances_products_product_id_salon_id] FOREIGN KEY([product_id], [salon_id])
REFERENCES [dbo].[products] ([id], [salon_id])
GO
ALTER TABLE [dbo].[branch_stock_balances] CHECK CONSTRAINT [FK_branch_stock_balances_products_product_id_salon_id]
GO
ALTER TABLE [dbo].[branches]  WITH CHECK ADD  CONSTRAINT [FK_branches_salons_salon_id] FOREIGN KEY([salon_id])
REFERENCES [dbo].[salons] ([id])
GO
ALTER TABLE [dbo].[branches] CHECK CONSTRAINT [FK_branches_salons_salon_id]
GO
ALTER TABLE [dbo].[commission_rules]  WITH CHECK ADD  CONSTRAINT [FK_commission_rules_branches_branch_id_salon_id] FOREIGN KEY([branch_id], [salon_id])
REFERENCES [dbo].[branches] ([id], [salon_id])
GO
ALTER TABLE [dbo].[commission_rules] CHECK CONSTRAINT [FK_commission_rules_branches_branch_id_salon_id]
GO
ALTER TABLE [dbo].[commission_rules]  WITH CHECK ADD  CONSTRAINT [FK_commission_rules_employees_employee_id_salon_id] FOREIGN KEY([employee_id], [salon_id])
REFERENCES [dbo].[employees] ([id], [salon_id])
GO
ALTER TABLE [dbo].[commission_rules] CHECK CONSTRAINT [FK_commission_rules_employees_employee_id_salon_id]
GO
ALTER TABLE [dbo].[commission_rules]  WITH CHECK ADD  CONSTRAINT [FK_commission_rules_products_product_id_salon_id] FOREIGN KEY([product_id], [salon_id])
REFERENCES [dbo].[products] ([id], [salon_id])
GO
ALTER TABLE [dbo].[commission_rules] CHECK CONSTRAINT [FK_commission_rules_products_product_id_salon_id]
GO
ALTER TABLE [dbo].[commission_rules]  WITH CHECK ADD  CONSTRAINT [FK_commission_rules_services_service_id_salon_id] FOREIGN KEY([service_id], [salon_id])
REFERENCES [dbo].[services] ([id], [salon_id])
GO
ALTER TABLE [dbo].[commission_rules] CHECK CONSTRAINT [FK_commission_rules_services_service_id_salon_id]
GO
ALTER TABLE [dbo].[customer_activations]  WITH CHECK ADD  CONSTRAINT [FK_customer_activations_branches_default_branch_id_salon_id] FOREIGN KEY([default_branch_id], [salon_id])
REFERENCES [dbo].[branches] ([id], [salon_id])
GO
ALTER TABLE [dbo].[customer_activations] CHECK CONSTRAINT [FK_customer_activations_branches_default_branch_id_salon_id]
GO
ALTER TABLE [dbo].[customer_activations]  WITH CHECK ADD  CONSTRAINT [FK_customer_activations_customers_customer_id_salon_id] FOREIGN KEY([customer_id], [salon_id])
REFERENCES [dbo].[customers] ([id], [salon_id])
GO
ALTER TABLE [dbo].[customer_activations] CHECK CONSTRAINT [FK_customer_activations_customers_customer_id_salon_id]
GO
ALTER TABLE [dbo].[customer_appointment_reviews]  WITH CHECK ADD  CONSTRAINT [FK_customer_appointment_reviews_appointments_appointment_id] FOREIGN KEY([appointment_id])
REFERENCES [dbo].[appointments] ([id])
GO
ALTER TABLE [dbo].[customer_appointment_reviews] CHECK CONSTRAINT [FK_customer_appointment_reviews_appointments_appointment_id]
GO
ALTER TABLE [dbo].[customer_appointment_reviews]  WITH CHECK ADD  CONSTRAINT [FK_customer_appointment_reviews_customers_customer_id_salon_id] FOREIGN KEY([customer_id], [salon_id])
REFERENCES [dbo].[customers] ([id], [salon_id])
GO
ALTER TABLE [dbo].[customer_appointment_reviews] CHECK CONSTRAINT [FK_customer_appointment_reviews_customers_customer_id_salon_id]
GO
ALTER TABLE [dbo].[customer_device_registrations]  WITH CHECK ADD  CONSTRAINT [FK_customer_device_registrations_customers_customer_id_salon_id] FOREIGN KEY([customer_id], [salon_id])
REFERENCES [dbo].[customers] ([id], [salon_id])
GO
ALTER TABLE [dbo].[customer_device_registrations] CHECK CONSTRAINT [FK_customer_device_registrations_customers_customer_id_salon_id]
GO
ALTER TABLE [dbo].[customer_favourites]  WITH CHECK ADD  CONSTRAINT [FK_customer_favourites_customers_customer_id_salon_id] FOREIGN KEY([customer_id], [salon_id])
REFERENCES [dbo].[customers] ([id], [salon_id])
GO
ALTER TABLE [dbo].[customer_favourites] CHECK CONSTRAINT [FK_customer_favourites_customers_customer_id_salon_id]
GO
ALTER TABLE [dbo].[customer_notifications]  WITH CHECK ADD  CONSTRAINT [FK_customer_notifications_customers_customer_id_salon_id] FOREIGN KEY([customer_id], [salon_id])
REFERENCES [dbo].[customers] ([id], [salon_id])
GO
ALTER TABLE [dbo].[customer_notifications] CHECK CONSTRAINT [FK_customer_notifications_customers_customer_id_salon_id]
GO
ALTER TABLE [dbo].[customer_offer_branches]  WITH CHECK ADD  CONSTRAINT [FK_customer_offer_branches_branches_branch_id] FOREIGN KEY([branch_id])
REFERENCES [dbo].[branches] ([id])
GO
ALTER TABLE [dbo].[customer_offer_branches] CHECK CONSTRAINT [FK_customer_offer_branches_branches_branch_id]
GO
ALTER TABLE [dbo].[customer_offer_branches]  WITH CHECK ADD  CONSTRAINT [FK_customer_offer_branches_customer_offers_offer_id] FOREIGN KEY([offer_id])
REFERENCES [dbo].[customer_offers] ([id])
ON DELETE CASCADE
GO
ALTER TABLE [dbo].[customer_offer_branches] CHECK CONSTRAINT [FK_customer_offer_branches_customer_offers_offer_id]
GO
ALTER TABLE [dbo].[customer_offer_redemptions]  WITH CHECK ADD  CONSTRAINT [FK_customer_offer_redemptions_branches_branch_id] FOREIGN KEY([branch_id])
REFERENCES [dbo].[branches] ([id])
GO
ALTER TABLE [dbo].[customer_offer_redemptions] CHECK CONSTRAINT [FK_customer_offer_redemptions_branches_branch_id]
GO
ALTER TABLE [dbo].[customer_offer_redemptions]  WITH CHECK ADD  CONSTRAINT [FK_customer_offer_redemptions_customer_offers_offer_id] FOREIGN KEY([offer_id])
REFERENCES [dbo].[customer_offers] ([id])
GO
ALTER TABLE [dbo].[customer_offer_redemptions] CHECK CONSTRAINT [FK_customer_offer_redemptions_customer_offers_offer_id]
GO
ALTER TABLE [dbo].[customer_offer_redemptions]  WITH CHECK ADD  CONSTRAINT [FK_customer_offer_redemptions_customers_customer_id] FOREIGN KEY([customer_id])
REFERENCES [dbo].[customers] ([id])
GO
ALTER TABLE [dbo].[customer_offer_redemptions] CHECK CONSTRAINT [FK_customer_offer_redemptions_customers_customer_id]
GO
ALTER TABLE [dbo].[customer_offer_services]  WITH CHECK ADD  CONSTRAINT [FK_customer_offer_services_customer_offers_offer_id] FOREIGN KEY([offer_id])
REFERENCES [dbo].[customer_offers] ([id])
ON DELETE CASCADE
GO
ALTER TABLE [dbo].[customer_offer_services] CHECK CONSTRAINT [FK_customer_offer_services_customer_offers_offer_id]
GO
ALTER TABLE [dbo].[customer_offer_services]  WITH CHECK ADD  CONSTRAINT [FK_customer_offer_services_services_service_id] FOREIGN KEY([service_id])
REFERENCES [dbo].[services] ([id])
GO
ALTER TABLE [dbo].[customer_offer_services] CHECK CONSTRAINT [FK_customer_offer_services_services_service_id]
GO
ALTER TABLE [dbo].[customer_package_balances]  WITH CHECK ADD  CONSTRAINT [FK_customer_package_balances_customer_packages_customer_package_id_salon_id] FOREIGN KEY([customer_package_id], [salon_id])
REFERENCES [dbo].[customer_packages] ([id], [salon_id])
GO
ALTER TABLE [dbo].[customer_package_balances] CHECK CONSTRAINT [FK_customer_package_balances_customer_packages_customer_package_id_salon_id]
GO
ALTER TABLE [dbo].[customer_package_balances]  WITH CHECK ADD  CONSTRAINT [FK_customer_package_balances_service_package_items_service_package_item_id_salon_id] FOREIGN KEY([service_package_item_id], [salon_id])
REFERENCES [dbo].[service_package_items] ([id], [salon_id])
GO
ALTER TABLE [dbo].[customer_package_balances] CHECK CONSTRAINT [FK_customer_package_balances_service_package_items_service_package_item_id_salon_id]
GO
ALTER TABLE [dbo].[customer_package_balances]  WITH CHECK ADD  CONSTRAINT [FK_customer_package_balances_services_service_id_salon_id] FOREIGN KEY([service_id], [salon_id])
REFERENCES [dbo].[services] ([id], [salon_id])
GO
ALTER TABLE [dbo].[customer_package_balances] CHECK CONSTRAINT [FK_customer_package_balances_services_service_id_salon_id]
GO
ALTER TABLE [dbo].[customer_package_usage_transactions]  WITH CHECK ADD  CONSTRAINT [FK_customer_package_usage_transactions_branches_branch_id_salon_id] FOREIGN KEY([branch_id], [salon_id])
REFERENCES [dbo].[branches] ([id], [salon_id])
GO
ALTER TABLE [dbo].[customer_package_usage_transactions] CHECK CONSTRAINT [FK_customer_package_usage_transactions_branches_branch_id_salon_id]
GO
ALTER TABLE [dbo].[customer_package_usage_transactions]  WITH CHECK ADD  CONSTRAINT [FK_customer_package_usage_transactions_customer_package_balances_customer_package_balance_id_salon_id_customer_package_id] FOREIGN KEY([customer_package_balance_id], [salon_id], [customer_package_id])
REFERENCES [dbo].[customer_package_balances] ([id], [salon_id], [customer_package_id])
GO
ALTER TABLE [dbo].[customer_package_usage_transactions] CHECK CONSTRAINT [FK_customer_package_usage_transactions_customer_package_balances_customer_package_balance_id_salon_id_customer_package_id]
GO
ALTER TABLE [dbo].[customer_package_usage_transactions]  WITH CHECK ADD  CONSTRAINT [FK_customer_package_usage_transactions_customer_package_usage_transactions_reverses_transaction_id_salon_id_customer_package_id] FOREIGN KEY([reverses_transaction_id], [salon_id], [customer_package_id])
REFERENCES [dbo].[customer_package_usage_transactions] ([id], [salon_id], [customer_package_id])
GO
ALTER TABLE [dbo].[customer_package_usage_transactions] CHECK CONSTRAINT [FK_customer_package_usage_transactions_customer_package_usage_transactions_reverses_transaction_id_salon_id_customer_package_id]
GO
ALTER TABLE [dbo].[customer_package_usage_transactions]  WITH CHECK ADD  CONSTRAINT [FK_customer_package_usage_transactions_customer_packages_customer_package_id_salon_id] FOREIGN KEY([customer_package_id], [salon_id])
REFERENCES [dbo].[customer_packages] ([id], [salon_id])
GO
ALTER TABLE [dbo].[customer_package_usage_transactions] CHECK CONSTRAINT [FK_customer_package_usage_transactions_customer_packages_customer_package_id_salon_id]
GO
ALTER TABLE [dbo].[customer_package_usage_transactions]  WITH CHECK ADD  CONSTRAINT [FK_customer_package_usage_transactions_customers_customer_id_salon_id] FOREIGN KEY([customer_id], [salon_id])
REFERENCES [dbo].[customers] ([id], [salon_id])
GO
ALTER TABLE [dbo].[customer_package_usage_transactions] CHECK CONSTRAINT [FK_customer_package_usage_transactions_customers_customer_id_salon_id]
GO
ALTER TABLE [dbo].[customer_package_usage_transactions]  WITH CHECK ADD  CONSTRAINT [FK_customer_package_usage_transactions_invoice_lines_invoice_line_id_salon_id_invoice_id] FOREIGN KEY([invoice_line_id], [salon_id], [invoice_id])
REFERENCES [dbo].[invoice_lines] ([id], [salon_id], [invoice_id])
GO
ALTER TABLE [dbo].[customer_package_usage_transactions] CHECK CONSTRAINT [FK_customer_package_usage_transactions_invoice_lines_invoice_line_id_salon_id_invoice_id]
GO
ALTER TABLE [dbo].[customer_package_usage_transactions]  WITH CHECK ADD  CONSTRAINT [FK_customer_package_usage_transactions_sales_returns_sales_return_id_salon_id_branch_id_invoice_id] FOREIGN KEY([sales_return_id], [salon_id], [branch_id], [invoice_id])
REFERENCES [dbo].[sales_returns] ([id], [salon_id], [branch_id], [invoice_id])
GO
ALTER TABLE [dbo].[customer_package_usage_transactions] CHECK CONSTRAINT [FK_customer_package_usage_transactions_sales_returns_sales_return_id_salon_id_branch_id_invoice_id]
GO
ALTER TABLE [dbo].[customer_package_usage_transactions]  WITH CHECK ADD  CONSTRAINT [FK_customer_package_usage_transactions_salon_invoices_invoice_id_salon_id_branch_id] FOREIGN KEY([invoice_id], [salon_id], [branch_id])
REFERENCES [dbo].[salon_invoices] ([id], [salon_id], [branch_id])
GO
ALTER TABLE [dbo].[customer_package_usage_transactions] CHECK CONSTRAINT [FK_customer_package_usage_transactions_salon_invoices_invoice_id_salon_id_branch_id]
GO
ALTER TABLE [dbo].[customer_package_usage_transactions]  WITH CHECK ADD  CONSTRAINT [FK_customer_package_usage_transactions_services_service_id_salon_id] FOREIGN KEY([service_id], [salon_id])
REFERENCES [dbo].[services] ([id], [salon_id])
GO
ALTER TABLE [dbo].[customer_package_usage_transactions] CHECK CONSTRAINT [FK_customer_package_usage_transactions_services_service_id_salon_id]
GO
ALTER TABLE [dbo].[customer_packages]  WITH CHECK ADD  CONSTRAINT [FK_customer_packages_branches_purchase_branch_id_salon_id] FOREIGN KEY([purchase_branch_id], [salon_id])
REFERENCES [dbo].[branches] ([id], [salon_id])
GO
ALTER TABLE [dbo].[customer_packages] CHECK CONSTRAINT [FK_customer_packages_branches_purchase_branch_id_salon_id]
GO
ALTER TABLE [dbo].[customer_packages]  WITH CHECK ADD  CONSTRAINT [FK_customer_packages_customers_customer_id_salon_id] FOREIGN KEY([customer_id], [salon_id])
REFERENCES [dbo].[customers] ([id], [salon_id])
GO
ALTER TABLE [dbo].[customer_packages] CHECK CONSTRAINT [FK_customer_packages_customers_customer_id_salon_id]
GO
ALTER TABLE [dbo].[customer_packages]  WITH CHECK ADD  CONSTRAINT [FK_customer_packages_invoice_lines_purchase_invoice_line_id_salon_id_purchase_invoice_id] FOREIGN KEY([purchase_invoice_line_id], [salon_id], [purchase_invoice_id])
REFERENCES [dbo].[invoice_lines] ([id], [salon_id], [invoice_id])
GO
ALTER TABLE [dbo].[customer_packages] CHECK CONSTRAINT [FK_customer_packages_invoice_lines_purchase_invoice_line_id_salon_id_purchase_invoice_id]
GO
ALTER TABLE [dbo].[customer_packages]  WITH CHECK ADD  CONSTRAINT [FK_customer_packages_salon_invoices_purchase_invoice_id_salon_id_purchase_branch_id] FOREIGN KEY([purchase_invoice_id], [salon_id], [purchase_branch_id])
REFERENCES [dbo].[salon_invoices] ([id], [salon_id], [branch_id])
GO
ALTER TABLE [dbo].[customer_packages] CHECK CONSTRAINT [FK_customer_packages_salon_invoices_purchase_invoice_id_salon_id_purchase_branch_id]
GO
ALTER TABLE [dbo].[customer_packages]  WITH CHECK ADD  CONSTRAINT [FK_customer_packages_service_packages_service_package_id_salon_id] FOREIGN KEY([service_package_id], [salon_id])
REFERENCES [dbo].[service_packages] ([id], [salon_id])
GO
ALTER TABLE [dbo].[customer_packages] CHECK CONSTRAINT [FK_customer_packages_service_packages_service_package_id_salon_id]
GO
ALTER TABLE [dbo].[customer_password_reset_challenges]  WITH CHECK ADD  CONSTRAINT [FK_customer_password_reset_challenges_app_users_user_id] FOREIGN KEY([user_id])
REFERENCES [dbo].[app_users] ([id])
GO
ALTER TABLE [dbo].[customer_password_reset_challenges] CHECK CONSTRAINT [FK_customer_password_reset_challenges_app_users_user_id]
GO
ALTER TABLE [dbo].[customer_signup_challenges]  WITH CHECK ADD  CONSTRAINT [FK_customer_signup_challenges_branches_default_branch_id_salon_id] FOREIGN KEY([default_branch_id], [salon_id])
REFERENCES [dbo].[branches] ([id], [salon_id])
GO
ALTER TABLE [dbo].[customer_signup_challenges] CHECK CONSTRAINT [FK_customer_signup_challenges_branches_default_branch_id_salon_id]
GO
ALTER TABLE [dbo].[customer_signup_challenges]  WITH CHECK ADD  CONSTRAINT [FK_customer_signup_challenges_salons_salon_id] FOREIGN KEY([salon_id])
REFERENCES [dbo].[salons] ([id])
GO
ALTER TABLE [dbo].[customer_signup_challenges] CHECK CONSTRAINT [FK_customer_signup_challenges_salons_salon_id]
GO
ALTER TABLE [dbo].[customers]  WITH CHECK ADD  CONSTRAINT [FK_customers_salons_salon_id] FOREIGN KEY([salon_id])
REFERENCES [dbo].[salons] ([id])
GO
ALTER TABLE [dbo].[customers] CHECK CONSTRAINT [FK_customers_salons_salon_id]
GO
ALTER TABLE [dbo].[document_sequences]  WITH CHECK ADD  CONSTRAINT [FK_document_sequences_branches_branch_id] FOREIGN KEY([branch_id])
REFERENCES [dbo].[branches] ([id])
GO
ALTER TABLE [dbo].[document_sequences] CHECK CONSTRAINT [FK_document_sequences_branches_branch_id]
GO
ALTER TABLE [dbo].[document_sequences]  WITH CHECK ADD  CONSTRAINT [FK_document_sequences_salons_salon_id] FOREIGN KEY([salon_id])
REFERENCES [dbo].[salons] ([id])
ON DELETE CASCADE
GO
ALTER TABLE [dbo].[document_sequences] CHECK CONSTRAINT [FK_document_sequences_salons_salon_id]
GO
ALTER TABLE [dbo].[employee_availability_rules]  WITH CHECK ADD  CONSTRAINT [FK_employee_availability_rules_branches_branch_id_salon_id] FOREIGN KEY([branch_id], [salon_id])
REFERENCES [dbo].[branches] ([id], [salon_id])
GO
ALTER TABLE [dbo].[employee_availability_rules] CHECK CONSTRAINT [FK_employee_availability_rules_branches_branch_id_salon_id]
GO
ALTER TABLE [dbo].[employee_availability_rules]  WITH CHECK ADD  CONSTRAINT [FK_employee_availability_rules_employees_employee_id_salon_id] FOREIGN KEY([employee_id], [salon_id])
REFERENCES [dbo].[employees] ([id], [salon_id])
GO
ALTER TABLE [dbo].[employee_availability_rules] CHECK CONSTRAINT [FK_employee_availability_rules_employees_employee_id_salon_id]
GO
ALTER TABLE [dbo].[employee_branch_assignments]  WITH CHECK ADD  CONSTRAINT [FK_employee_branch_assignments_branches_branch_id_salon_id] FOREIGN KEY([branch_id], [salon_id])
REFERENCES [dbo].[branches] ([id], [salon_id])
GO
ALTER TABLE [dbo].[employee_branch_assignments] CHECK CONSTRAINT [FK_employee_branch_assignments_branches_branch_id_salon_id]
GO
ALTER TABLE [dbo].[employee_branch_assignments]  WITH CHECK ADD  CONSTRAINT [FK_employee_branch_assignments_employees_employee_id_salon_id] FOREIGN KEY([employee_id], [salon_id])
REFERENCES [dbo].[employees] ([id], [salon_id])
GO
ALTER TABLE [dbo].[employee_branch_assignments] CHECK CONSTRAINT [FK_employee_branch_assignments_employees_employee_id_salon_id]
GO
ALTER TABLE [dbo].[employee_commissions]  WITH CHECK ADD  CONSTRAINT [FK_employee_commissions_commission_rules_commission_rule_id_salon_id] FOREIGN KEY([commission_rule_id], [salon_id])
REFERENCES [dbo].[commission_rules] ([id], [salon_id])
GO
ALTER TABLE [dbo].[employee_commissions] CHECK CONSTRAINT [FK_employee_commissions_commission_rules_commission_rule_id_salon_id]
GO
ALTER TABLE [dbo].[employee_commissions]  WITH CHECK ADD  CONSTRAINT [FK_employee_commissions_employee_commissions_reverses_commission_id_salon_id] FOREIGN KEY([reverses_commission_id], [salon_id])
REFERENCES [dbo].[employee_commissions] ([id], [salon_id])
GO
ALTER TABLE [dbo].[employee_commissions] CHECK CONSTRAINT [FK_employee_commissions_employee_commissions_reverses_commission_id_salon_id]
GO
ALTER TABLE [dbo].[employee_commissions]  WITH CHECK ADD  CONSTRAINT [FK_employee_commissions_employees_employee_id_salon_id] FOREIGN KEY([employee_id], [salon_id])
REFERENCES [dbo].[employees] ([id], [salon_id])
GO
ALTER TABLE [dbo].[employee_commissions] CHECK CONSTRAINT [FK_employee_commissions_employees_employee_id_salon_id]
GO
ALTER TABLE [dbo].[employee_commissions]  WITH CHECK ADD  CONSTRAINT [FK_employee_commissions_invoice_line_employees_invoice_line_employee_id_salon_id_invoice_id_invoice_line_id_employee_id] FOREIGN KEY([invoice_line_employee_id], [salon_id], [invoice_id], [invoice_line_id], [employee_id])
REFERENCES [dbo].[invoice_line_employees] ([id], [salon_id], [invoice_id], [invoice_line_id], [employee_id])
GO
ALTER TABLE [dbo].[employee_commissions] CHECK CONSTRAINT [FK_employee_commissions_invoice_line_employees_invoice_line_employee_id_salon_id_invoice_id_invoice_line_id_employee_id]
GO
ALTER TABLE [dbo].[employee_commissions]  WITH CHECK ADD  CONSTRAINT [FK_employee_commissions_invoice_lines_invoice_line_id_salon_id_invoice_id] FOREIGN KEY([invoice_line_id], [salon_id], [invoice_id])
REFERENCES [dbo].[invoice_lines] ([id], [salon_id], [invoice_id])
GO
ALTER TABLE [dbo].[employee_commissions] CHECK CONSTRAINT [FK_employee_commissions_invoice_lines_invoice_line_id_salon_id_invoice_id]
GO
ALTER TABLE [dbo].[employee_commissions]  WITH CHECK ADD  CONSTRAINT [FK_employee_commissions_salon_invoices_invoice_id_salon_id_branch_id] FOREIGN KEY([invoice_id], [salon_id], [branch_id])
REFERENCES [dbo].[salon_invoices] ([id], [salon_id], [branch_id])
GO
ALTER TABLE [dbo].[employee_commissions] CHECK CONSTRAINT [FK_employee_commissions_salon_invoices_invoice_id_salon_id_branch_id]
GO
ALTER TABLE [dbo].[employee_shifts]  WITH CHECK ADD  CONSTRAINT [FK_employee_shifts_branches_branch_id_salon_id] FOREIGN KEY([branch_id], [salon_id])
REFERENCES [dbo].[branches] ([id], [salon_id])
GO
ALTER TABLE [dbo].[employee_shifts] CHECK CONSTRAINT [FK_employee_shifts_branches_branch_id_salon_id]
GO
ALTER TABLE [dbo].[employee_shifts]  WITH CHECK ADD  CONSTRAINT [FK_employee_shifts_employees_employee_id_salon_id] FOREIGN KEY([employee_id], [salon_id])
REFERENCES [dbo].[employees] ([id], [salon_id])
GO
ALTER TABLE [dbo].[employee_shifts] CHECK CONSTRAINT [FK_employee_shifts_employees_employee_id_salon_id]
GO
ALTER TABLE [dbo].[employee_skills]  WITH CHECK ADD  CONSTRAINT [FK_employee_skills_employees_employee_id_salon_id] FOREIGN KEY([employee_id], [salon_id])
REFERENCES [dbo].[employees] ([id], [salon_id])
GO
ALTER TABLE [dbo].[employee_skills] CHECK CONSTRAINT [FK_employee_skills_employees_employee_id_salon_id]
GO
ALTER TABLE [dbo].[employee_skills]  WITH CHECK ADD  CONSTRAINT [FK_employee_skills_services_service_id_salon_id] FOREIGN KEY([service_id], [salon_id])
REFERENCES [dbo].[services] ([id], [salon_id])
GO
ALTER TABLE [dbo].[employee_skills] CHECK CONSTRAINT [FK_employee_skills_services_service_id_salon_id]
GO
ALTER TABLE [dbo].[employee_time_off]  WITH CHECK ADD  CONSTRAINT [FK_employee_time_off_branches_branch_id_salon_id] FOREIGN KEY([branch_id], [salon_id])
REFERENCES [dbo].[branches] ([id], [salon_id])
GO
ALTER TABLE [dbo].[employee_time_off] CHECK CONSTRAINT [FK_employee_time_off_branches_branch_id_salon_id]
GO
ALTER TABLE [dbo].[employee_time_off]  WITH CHECK ADD  CONSTRAINT [FK_employee_time_off_employees_employee_id_salon_id] FOREIGN KEY([employee_id], [salon_id])
REFERENCES [dbo].[employees] ([id], [salon_id])
GO
ALTER TABLE [dbo].[employee_time_off] CHECK CONSTRAINT [FK_employee_time_off_employees_employee_id_salon_id]
GO
ALTER TABLE [dbo].[employees]  WITH CHECK ADD  CONSTRAINT [FK_employees_salons_salon_id] FOREIGN KEY([salon_id])
REFERENCES [dbo].[salons] ([id])
GO
ALTER TABLE [dbo].[employees] CHECK CONSTRAINT [FK_employees_salons_salon_id]
GO
ALTER TABLE [dbo].[goods_receipt_lines]  WITH CHECK ADD  CONSTRAINT [FK_goods_receipt_lines_goods_receipts_goods_receipt_id_salon_id_purchase_order_id] FOREIGN KEY([goods_receipt_id], [salon_id], [purchase_order_id])
REFERENCES [dbo].[goods_receipts] ([id], [salon_id], [purchase_order_id])
GO
ALTER TABLE [dbo].[goods_receipt_lines] CHECK CONSTRAINT [FK_goods_receipt_lines_goods_receipts_goods_receipt_id_salon_id_purchase_order_id]
GO
ALTER TABLE [dbo].[goods_receipt_lines]  WITH CHECK ADD  CONSTRAINT [FK_goods_receipt_lines_products_product_id_salon_id] FOREIGN KEY([product_id], [salon_id])
REFERENCES [dbo].[products] ([id], [salon_id])
GO
ALTER TABLE [dbo].[goods_receipt_lines] CHECK CONSTRAINT [FK_goods_receipt_lines_products_product_id_salon_id]
GO
ALTER TABLE [dbo].[goods_receipt_lines]  WITH CHECK ADD  CONSTRAINT [FK_goods_receipt_lines_purchase_order_lines_purchase_order_line_id_salon_id_purchase_order_id_product_id] FOREIGN KEY([purchase_order_line_id], [salon_id], [purchase_order_id], [product_id])
REFERENCES [dbo].[purchase_order_lines] ([id], [salon_id], [purchase_order_id], [product_id])
GO
ALTER TABLE [dbo].[goods_receipt_lines] CHECK CONSTRAINT [FK_goods_receipt_lines_purchase_order_lines_purchase_order_line_id_salon_id_purchase_order_id_product_id]
GO
ALTER TABLE [dbo].[goods_receipt_status_history]  WITH CHECK ADD  CONSTRAINT [FK_goods_receipt_status_history_goods_receipts_goods_receipt_id_salon_id] FOREIGN KEY([goods_receipt_id], [salon_id])
REFERENCES [dbo].[goods_receipts] ([id], [salon_id])
GO
ALTER TABLE [dbo].[goods_receipt_status_history] CHECK CONSTRAINT [FK_goods_receipt_status_history_goods_receipts_goods_receipt_id_salon_id]
GO
ALTER TABLE [dbo].[goods_receipts]  WITH CHECK ADD  CONSTRAINT [FK_goods_receipts_branches_branch_id_salon_id] FOREIGN KEY([branch_id], [salon_id])
REFERENCES [dbo].[branches] ([id], [salon_id])
GO
ALTER TABLE [dbo].[goods_receipts] CHECK CONSTRAINT [FK_goods_receipts_branches_branch_id_salon_id]
GO
ALTER TABLE [dbo].[goods_receipts]  WITH CHECK ADD  CONSTRAINT [FK_goods_receipts_purchase_orders_purchase_order_id_salon_id_branch_id_supplier_id] FOREIGN KEY([purchase_order_id], [salon_id], [branch_id], [supplier_id])
REFERENCES [dbo].[purchase_orders] ([id], [salon_id], [branch_id], [supplier_id])
GO
ALTER TABLE [dbo].[goods_receipts] CHECK CONSTRAINT [FK_goods_receipts_purchase_orders_purchase_order_id_salon_id_branch_id_supplier_id]
GO
ALTER TABLE [dbo].[goods_receipts]  WITH CHECK ADD  CONSTRAINT [FK_goods_receipts_salons_salon_id] FOREIGN KEY([salon_id])
REFERENCES [dbo].[salons] ([id])
GO
ALTER TABLE [dbo].[goods_receipts] CHECK CONSTRAINT [FK_goods_receipts_salons_salon_id]
GO
ALTER TABLE [dbo].[goods_receipts]  WITH CHECK ADD  CONSTRAINT [FK_goods_receipts_stock_transactions_posted_stock_transaction_id_salon_id_branch_id] FOREIGN KEY([posted_stock_transaction_id], [salon_id], [branch_id])
REFERENCES [dbo].[stock_transactions] ([id], [salon_id], [branch_id])
GO
ALTER TABLE [dbo].[goods_receipts] CHECK CONSTRAINT [FK_goods_receipts_stock_transactions_posted_stock_transaction_id_salon_id_branch_id]
GO
ALTER TABLE [dbo].[goods_receipts]  WITH CHECK ADD  CONSTRAINT [FK_goods_receipts_stock_transactions_reversal_stock_transaction_id_salon_id_branch_id] FOREIGN KEY([reversal_stock_transaction_id], [salon_id], [branch_id])
REFERENCES [dbo].[stock_transactions] ([id], [salon_id], [branch_id])
GO
ALTER TABLE [dbo].[goods_receipts] CHECK CONSTRAINT [FK_goods_receipts_stock_transactions_reversal_stock_transaction_id_salon_id_branch_id]
GO
ALTER TABLE [dbo].[goods_receipts]  WITH CHECK ADD  CONSTRAINT [FK_goods_receipts_suppliers_supplier_id_salon_id] FOREIGN KEY([supplier_id], [salon_id])
REFERENCES [dbo].[suppliers] ([id], [salon_id])
GO
ALTER TABLE [dbo].[goods_receipts] CHECK CONSTRAINT [FK_goods_receipts_suppliers_supplier_id_salon_id]
GO
ALTER TABLE [dbo].[inventory_transfer_lines]  WITH CHECK ADD  CONSTRAINT [FK_inventory_transfer_lines_inventory_transfers_inventory_transfer_id_salon_id] FOREIGN KEY([inventory_transfer_id], [salon_id])
REFERENCES [dbo].[inventory_transfers] ([id], [salon_id])
GO
ALTER TABLE [dbo].[inventory_transfer_lines] CHECK CONSTRAINT [FK_inventory_transfer_lines_inventory_transfers_inventory_transfer_id_salon_id]
GO
ALTER TABLE [dbo].[inventory_transfer_lines]  WITH CHECK ADD  CONSTRAINT [FK_inventory_transfer_lines_products_product_id_salon_id] FOREIGN KEY([product_id], [salon_id])
REFERENCES [dbo].[products] ([id], [salon_id])
GO
ALTER TABLE [dbo].[inventory_transfer_lines] CHECK CONSTRAINT [FK_inventory_transfer_lines_products_product_id_salon_id]
GO
ALTER TABLE [dbo].[inventory_transfer_status_history]  WITH CHECK ADD  CONSTRAINT [FK_inventory_transfer_status_history_inventory_transfers_inventory_transfer_id_salon_id] FOREIGN KEY([inventory_transfer_id], [salon_id])
REFERENCES [dbo].[inventory_transfers] ([id], [salon_id])
GO
ALTER TABLE [dbo].[inventory_transfer_status_history] CHECK CONSTRAINT [FK_inventory_transfer_status_history_inventory_transfers_inventory_transfer_id_salon_id]
GO
ALTER TABLE [dbo].[inventory_transfers]  WITH CHECK ADD  CONSTRAINT [FK_inventory_transfers_branches_destination_branch_id_salon_id] FOREIGN KEY([destination_branch_id], [salon_id])
REFERENCES [dbo].[branches] ([id], [salon_id])
GO
ALTER TABLE [dbo].[inventory_transfers] CHECK CONSTRAINT [FK_inventory_transfers_branches_destination_branch_id_salon_id]
GO
ALTER TABLE [dbo].[inventory_transfers]  WITH CHECK ADD  CONSTRAINT [FK_inventory_transfers_branches_source_branch_id_salon_id] FOREIGN KEY([source_branch_id], [salon_id])
REFERENCES [dbo].[branches] ([id], [salon_id])
GO
ALTER TABLE [dbo].[inventory_transfers] CHECK CONSTRAINT [FK_inventory_transfers_branches_source_branch_id_salon_id]
GO
ALTER TABLE [dbo].[inventory_transfers]  WITH CHECK ADD  CONSTRAINT [FK_inventory_transfers_salons_salon_id] FOREIGN KEY([salon_id])
REFERENCES [dbo].[salons] ([id])
GO
ALTER TABLE [dbo].[inventory_transfers] CHECK CONSTRAINT [FK_inventory_transfers_salons_salon_id]
GO
ALTER TABLE [dbo].[inventory_transfers]  WITH CHECK ADD  CONSTRAINT [FK_inventory_transfers_stock_transactions_inbound_stock_transaction_id_salon_id_destination_branch_id] FOREIGN KEY([inbound_stock_transaction_id], [salon_id], [destination_branch_id])
REFERENCES [dbo].[stock_transactions] ([id], [salon_id], [branch_id])
GO
ALTER TABLE [dbo].[inventory_transfers] CHECK CONSTRAINT [FK_inventory_transfers_stock_transactions_inbound_stock_transaction_id_salon_id_destination_branch_id]
GO
ALTER TABLE [dbo].[inventory_transfers]  WITH CHECK ADD  CONSTRAINT [FK_inventory_transfers_stock_transactions_outbound_stock_transaction_id_salon_id_source_branch_id] FOREIGN KEY([outbound_stock_transaction_id], [salon_id], [source_branch_id])
REFERENCES [dbo].[stock_transactions] ([id], [salon_id], [branch_id])
GO
ALTER TABLE [dbo].[inventory_transfers] CHECK CONSTRAINT [FK_inventory_transfers_stock_transactions_outbound_stock_transaction_id_salon_id_source_branch_id]
GO
ALTER TABLE [dbo].[invoice_adjustment_allocations]  WITH CHECK ADD  CONSTRAINT [FK_invoice_adjustment_allocations_invoice_adjustments_invoice_adjustment_id_salon_id_invoice_id] FOREIGN KEY([invoice_adjustment_id], [salon_id], [invoice_id])
REFERENCES [dbo].[invoice_adjustments] ([id], [salon_id], [invoice_id])
GO
ALTER TABLE [dbo].[invoice_adjustment_allocations] CHECK CONSTRAINT [FK_invoice_adjustment_allocations_invoice_adjustments_invoice_adjustment_id_salon_id_invoice_id]
GO
ALTER TABLE [dbo].[invoice_adjustment_allocations]  WITH CHECK ADD  CONSTRAINT [FK_invoice_adjustment_allocations_invoice_lines_invoice_line_id_salon_id_invoice_id] FOREIGN KEY([invoice_line_id], [salon_id], [invoice_id])
REFERENCES [dbo].[invoice_lines] ([id], [salon_id], [invoice_id])
GO
ALTER TABLE [dbo].[invoice_adjustment_allocations] CHECK CONSTRAINT [FK_invoice_adjustment_allocations_invoice_lines_invoice_line_id_salon_id_invoice_id]
GO
ALTER TABLE [dbo].[invoice_adjustments]  WITH CHECK ADD  CONSTRAINT [FK_invoice_adjustments_customer_packages_source_customer_package_id_salon_id] FOREIGN KEY([source_customer_package_id], [salon_id])
REFERENCES [dbo].[customer_packages] ([id], [salon_id])
GO
ALTER TABLE [dbo].[invoice_adjustments] CHECK CONSTRAINT [FK_invoice_adjustments_customer_packages_source_customer_package_id_salon_id]
GO
ALTER TABLE [dbo].[invoice_adjustments]  WITH CHECK ADD  CONSTRAINT [FK_invoice_adjustments_invoice_lines_invoice_line_id_salon_id_invoice_id] FOREIGN KEY([invoice_line_id], [salon_id], [invoice_id])
REFERENCES [dbo].[invoice_lines] ([id], [salon_id], [invoice_id])
GO
ALTER TABLE [dbo].[invoice_adjustments] CHECK CONSTRAINT [FK_invoice_adjustments_invoice_lines_invoice_line_id_salon_id_invoice_id]
GO
ALTER TABLE [dbo].[invoice_adjustments]  WITH CHECK ADD  CONSTRAINT [FK_invoice_adjustments_loyalty_transactions_source_loyalty_transaction_id_salon_id] FOREIGN KEY([source_loyalty_transaction_id], [salon_id])
REFERENCES [dbo].[loyalty_transactions] ([id], [salon_id])
GO
ALTER TABLE [dbo].[invoice_adjustments] CHECK CONSTRAINT [FK_invoice_adjustments_loyalty_transactions_source_loyalty_transaction_id_salon_id]
GO
ALTER TABLE [dbo].[invoice_adjustments]  WITH CHECK ADD  CONSTRAINT [FK_invoice_adjustments_membership_subscriptions_source_membership_subscription_id_salon_id] FOREIGN KEY([source_membership_subscription_id], [salon_id])
REFERENCES [dbo].[membership_subscriptions] ([id], [salon_id])
GO
ALTER TABLE [dbo].[invoice_adjustments] CHECK CONSTRAINT [FK_invoice_adjustments_membership_subscriptions_source_membership_subscription_id_salon_id]
GO
ALTER TABLE [dbo].[invoice_adjustments]  WITH CHECK ADD  CONSTRAINT [FK_invoice_adjustments_salon_invoices_invoice_id_salon_id] FOREIGN KEY([invoice_id], [salon_id])
REFERENCES [dbo].[salon_invoices] ([id], [salon_id])
GO
ALTER TABLE [dbo].[invoice_adjustments] CHECK CONSTRAINT [FK_invoice_adjustments_salon_invoices_invoice_id_salon_id]
GO
ALTER TABLE [dbo].[invoice_line_employees]  WITH CHECK ADD  CONSTRAINT [FK_invoice_line_employees_employees_employee_id_salon_id] FOREIGN KEY([employee_id], [salon_id])
REFERENCES [dbo].[employees] ([id], [salon_id])
GO
ALTER TABLE [dbo].[invoice_line_employees] CHECK CONSTRAINT [FK_invoice_line_employees_employees_employee_id_salon_id]
GO
ALTER TABLE [dbo].[invoice_line_employees]  WITH CHECK ADD  CONSTRAINT [FK_invoice_line_employees_invoice_lines_invoice_line_id_salon_id_invoice_id] FOREIGN KEY([invoice_line_id], [salon_id], [invoice_id])
REFERENCES [dbo].[invoice_lines] ([id], [salon_id], [invoice_id])
GO
ALTER TABLE [dbo].[invoice_line_employees] CHECK CONSTRAINT [FK_invoice_line_employees_invoice_lines_invoice_line_id_salon_id_invoice_id]
GO
ALTER TABLE [dbo].[invoice_line_tax_components]  WITH CHECK ADD  CONSTRAINT [FK_invoice_line_tax_components_invoice_lines_invoice_line_id_salon_id_invoice_id] FOREIGN KEY([invoice_line_id], [salon_id], [invoice_id])
REFERENCES [dbo].[invoice_lines] ([id], [salon_id], [invoice_id])
GO
ALTER TABLE [dbo].[invoice_line_tax_components] CHECK CONSTRAINT [FK_invoice_line_tax_components_invoice_lines_invoice_line_id_salon_id_invoice_id]
GO
ALTER TABLE [dbo].[invoice_line_tax_components]  WITH CHECK ADD  CONSTRAINT [FK_invoice_line_tax_components_tax_components_source_tax_component_id_source_tax_scheme_id] FOREIGN KEY([source_tax_component_id], [source_tax_scheme_id])
REFERENCES [dbo].[tax_components] ([id], [tax_scheme_id])
GO
ALTER TABLE [dbo].[invoice_line_tax_components] CHECK CONSTRAINT [FK_invoice_line_tax_components_tax_components_source_tax_component_id_source_tax_scheme_id]
GO
ALTER TABLE [dbo].[invoice_line_tax_components]  WITH CHECK ADD  CONSTRAINT [FK_invoice_line_tax_components_tax_schemes_source_tax_scheme_id_salon_id] FOREIGN KEY([source_tax_scheme_id], [salon_id])
REFERENCES [dbo].[tax_schemes] ([id], [salon_id])
GO
ALTER TABLE [dbo].[invoice_line_tax_components] CHECK CONSTRAINT [FK_invoice_line_tax_components_tax_schemes_source_tax_scheme_id_salon_id]
GO
ALTER TABLE [dbo].[invoice_lines]  WITH CHECK ADD  CONSTRAINT [FK_invoice_lines_appointment_services_appointment_service_id_salon_id] FOREIGN KEY([appointment_service_id], [salon_id])
REFERENCES [dbo].[appointment_services] ([id], [salon_id])
GO
ALTER TABLE [dbo].[invoice_lines] CHECK CONSTRAINT [FK_invoice_lines_appointment_services_appointment_service_id_salon_id]
GO
ALTER TABLE [dbo].[invoice_lines]  WITH CHECK ADD  CONSTRAINT [FK_invoice_lines_membership_plans_membership_plan_id_salon_id] FOREIGN KEY([membership_plan_id], [salon_id])
REFERENCES [dbo].[membership_plans] ([id], [salon_id])
GO
ALTER TABLE [dbo].[invoice_lines] CHECK CONSTRAINT [FK_invoice_lines_membership_plans_membership_plan_id_salon_id]
GO
ALTER TABLE [dbo].[invoice_lines]  WITH CHECK ADD  CONSTRAINT [FK_invoice_lines_products_product_id_salon_id] FOREIGN KEY([product_id], [salon_id])
REFERENCES [dbo].[products] ([id], [salon_id])
GO
ALTER TABLE [dbo].[invoice_lines] CHECK CONSTRAINT [FK_invoice_lines_products_product_id_salon_id]
GO
ALTER TABLE [dbo].[invoice_lines]  WITH CHECK ADD  CONSTRAINT [FK_invoice_lines_salon_invoices_invoice_id_salon_id] FOREIGN KEY([invoice_id], [salon_id])
REFERENCES [dbo].[salon_invoices] ([id], [salon_id])
GO
ALTER TABLE [dbo].[invoice_lines] CHECK CONSTRAINT [FK_invoice_lines_salon_invoices_invoice_id_salon_id]
GO
ALTER TABLE [dbo].[invoice_lines]  WITH CHECK ADD  CONSTRAINT [FK_invoice_lines_service_packages_service_package_id_salon_id] FOREIGN KEY([service_package_id], [salon_id])
REFERENCES [dbo].[service_packages] ([id], [salon_id])
GO
ALTER TABLE [dbo].[invoice_lines] CHECK CONSTRAINT [FK_invoice_lines_service_packages_service_package_id_salon_id]
GO
ALTER TABLE [dbo].[invoice_lines]  WITH CHECK ADD  CONSTRAINT [FK_invoice_lines_services_service_id_salon_id] FOREIGN KEY([service_id], [salon_id])
REFERENCES [dbo].[services] ([id], [salon_id])
GO
ALTER TABLE [dbo].[invoice_lines] CHECK CONSTRAINT [FK_invoice_lines_services_service_id_salon_id]
GO
ALTER TABLE [dbo].[invoice_lines_temp]  WITH CHECK ADD  CONSTRAINT [FK_invoice_lines_temp_app_users_user_id] FOREIGN KEY([user_id])
REFERENCES [dbo].[app_users] ([id])
GO
ALTER TABLE [dbo].[invoice_lines_temp] CHECK CONSTRAINT [FK_invoice_lines_temp_app_users_user_id]
GO
ALTER TABLE [dbo].[invoice_lines_temp]  WITH CHECK ADD  CONSTRAINT [FK_invoice_lines_temp_branches_branch_id] FOREIGN KEY([branch_id])
REFERENCES [dbo].[branches] ([id])
GO
ALTER TABLE [dbo].[invoice_lines_temp] CHECK CONSTRAINT [FK_invoice_lines_temp_branches_branch_id]
GO
ALTER TABLE [dbo].[invoice_payment_status_history]  WITH CHECK ADD  CONSTRAINT [FK_invoice_payment_status_history_invoice_payments_invoice_payment_id_salon_id_branch_id_invoice_id] FOREIGN KEY([invoice_payment_id], [salon_id], [branch_id], [invoice_id])
REFERENCES [dbo].[invoice_payments] ([id], [salon_id], [branch_id], [invoice_id])
GO
ALTER TABLE [dbo].[invoice_payment_status_history] CHECK CONSTRAINT [FK_invoice_payment_status_history_invoice_payments_invoice_payment_id_salon_id_branch_id_invoice_id]
GO
ALTER TABLE [dbo].[invoice_payments]  WITH CHECK ADD  CONSTRAINT [FK_invoice_payments_invoice_payments_parent_payment_id_salon_id_branch_id_invoice_id] FOREIGN KEY([parent_payment_id], [salon_id], [branch_id], [invoice_id])
REFERENCES [dbo].[invoice_payments] ([id], [salon_id], [branch_id], [invoice_id])
GO
ALTER TABLE [dbo].[invoice_payments] CHECK CONSTRAINT [FK_invoice_payments_invoice_payments_parent_payment_id_salon_id_branch_id_invoice_id]
GO
ALTER TABLE [dbo].[invoice_payments]  WITH CHECK ADD  CONSTRAINT [FK_invoice_payments_payment_method_catalog_payment_method_id] FOREIGN KEY([payment_method_id])
REFERENCES [dbo].[payment_method_catalog] ([id])
GO
ALTER TABLE [dbo].[invoice_payments] CHECK CONSTRAINT [FK_invoice_payments_payment_method_catalog_payment_method_id]
GO
ALTER TABLE [dbo].[invoice_payments]  WITH CHECK ADD  CONSTRAINT [FK_invoice_payments_sales_returns_sales_return_id_salon_id_branch_id_invoice_id] FOREIGN KEY([sales_return_id], [salon_id], [branch_id], [invoice_id])
REFERENCES [dbo].[sales_returns] ([id], [salon_id], [branch_id], [invoice_id])
GO
ALTER TABLE [dbo].[invoice_payments] CHECK CONSTRAINT [FK_invoice_payments_sales_returns_sales_return_id_salon_id_branch_id_invoice_id]
GO
ALTER TABLE [dbo].[invoice_payments]  WITH CHECK ADD  CONSTRAINT [FK_invoice_payments_salon_invoices_invoice_id_salon_id_branch_id] FOREIGN KEY([invoice_id], [salon_id], [branch_id])
REFERENCES [dbo].[salon_invoices] ([id], [salon_id], [branch_id])
GO
ALTER TABLE [dbo].[invoice_payments] CHECK CONSTRAINT [FK_invoice_payments_salon_invoices_invoice_id_salon_id_branch_id]
GO
ALTER TABLE [dbo].[invoice_payments]  WITH CHECK ADD  CONSTRAINT [FK_invoice_payments_salon_payment_methods_salon_payment_method_id_salon_id_payment_method_id] FOREIGN KEY([salon_payment_method_id], [salon_id], [payment_method_id])
REFERENCES [dbo].[salon_payment_methods] ([id], [salon_id], [payment_method_id])
GO
ALTER TABLE [dbo].[invoice_payments] CHECK CONSTRAINT [FK_invoice_payments_salon_payment_methods_salon_payment_method_id_salon_id_payment_method_id]
GO
ALTER TABLE [dbo].[invoice_status_history]  WITH CHECK ADD  CONSTRAINT [FK_invoice_status_history_salon_invoices_invoice_id_salon_id_branch_id] FOREIGN KEY([invoice_id], [salon_id], [branch_id])
REFERENCES [dbo].[salon_invoices] ([id], [salon_id], [branch_id])
GO
ALTER TABLE [dbo].[invoice_status_history] CHECK CONSTRAINT [FK_invoice_status_history_salon_invoices_invoice_id_salon_id_branch_id]
GO
ALTER TABLE [dbo].[loyalty_accounts]  WITH CHECK ADD  CONSTRAINT [FK_loyalty_accounts_customers_customer_id_salon_id] FOREIGN KEY([customer_id], [salon_id])
REFERENCES [dbo].[customers] ([id], [salon_id])
GO
ALTER TABLE [dbo].[loyalty_accounts] CHECK CONSTRAINT [FK_loyalty_accounts_customers_customer_id_salon_id]
GO
ALTER TABLE [dbo].[loyalty_transactions]  WITH CHECK ADD  CONSTRAINT [FK_loyalty_transactions_branches_branch_id_salon_id] FOREIGN KEY([branch_id], [salon_id])
REFERENCES [dbo].[branches] ([id], [salon_id])
GO
ALTER TABLE [dbo].[loyalty_transactions] CHECK CONSTRAINT [FK_loyalty_transactions_branches_branch_id_salon_id]
GO
ALTER TABLE [dbo].[loyalty_transactions]  WITH CHECK ADD  CONSTRAINT [FK_loyalty_transactions_customers_customer_id_salon_id] FOREIGN KEY([customer_id], [salon_id])
REFERENCES [dbo].[customers] ([id], [salon_id])
GO
ALTER TABLE [dbo].[loyalty_transactions] CHECK CONSTRAINT [FK_loyalty_transactions_customers_customer_id_salon_id]
GO
ALTER TABLE [dbo].[loyalty_transactions]  WITH CHECK ADD  CONSTRAINT [FK_loyalty_transactions_invoice_lines_invoice_line_id_salon_id_invoice_id] FOREIGN KEY([invoice_line_id], [salon_id], [invoice_id])
REFERENCES [dbo].[invoice_lines] ([id], [salon_id], [invoice_id])
GO
ALTER TABLE [dbo].[loyalty_transactions] CHECK CONSTRAINT [FK_loyalty_transactions_invoice_lines_invoice_line_id_salon_id_invoice_id]
GO
ALTER TABLE [dbo].[loyalty_transactions]  WITH CHECK ADD  CONSTRAINT [FK_loyalty_transactions_loyalty_accounts_loyalty_account_id_salon_id_customer_id] FOREIGN KEY([loyalty_account_id], [salon_id], [customer_id])
REFERENCES [dbo].[loyalty_accounts] ([id], [salon_id], [customer_id])
GO
ALTER TABLE [dbo].[loyalty_transactions] CHECK CONSTRAINT [FK_loyalty_transactions_loyalty_accounts_loyalty_account_id_salon_id_customer_id]
GO
ALTER TABLE [dbo].[loyalty_transactions]  WITH CHECK ADD  CONSTRAINT [FK_loyalty_transactions_loyalty_transactions_reverses_transaction_id_salon_id_loyalty_account_id_customer_id] FOREIGN KEY([reverses_transaction_id], [salon_id], [loyalty_account_id], [customer_id])
REFERENCES [dbo].[loyalty_transactions] ([id], [salon_id], [loyalty_account_id], [customer_id])
GO
ALTER TABLE [dbo].[loyalty_transactions] CHECK CONSTRAINT [FK_loyalty_transactions_loyalty_transactions_reverses_transaction_id_salon_id_loyalty_account_id_customer_id]
GO
ALTER TABLE [dbo].[loyalty_transactions]  WITH CHECK ADD  CONSTRAINT [FK_loyalty_transactions_sales_returns_sales_return_id_salon_id_branch_id_invoice_id] FOREIGN KEY([sales_return_id], [salon_id], [branch_id], [invoice_id])
REFERENCES [dbo].[sales_returns] ([id], [salon_id], [branch_id], [invoice_id])
GO
ALTER TABLE [dbo].[loyalty_transactions] CHECK CONSTRAINT [FK_loyalty_transactions_sales_returns_sales_return_id_salon_id_branch_id_invoice_id]
GO
ALTER TABLE [dbo].[loyalty_transactions]  WITH CHECK ADD  CONSTRAINT [FK_loyalty_transactions_salon_invoices_invoice_id_salon_id_branch_id] FOREIGN KEY([invoice_id], [salon_id], [branch_id])
REFERENCES [dbo].[salon_invoices] ([id], [salon_id], [branch_id])
GO
ALTER TABLE [dbo].[loyalty_transactions] CHECK CONSTRAINT [FK_loyalty_transactions_salon_invoices_invoice_id_salon_id_branch_id]
GO
ALTER TABLE [dbo].[membership_plans]  WITH CHECK ADD  CONSTRAINT [FK_membership_plans_salons_salon_id] FOREIGN KEY([salon_id])
REFERENCES [dbo].[salons] ([id])
GO
ALTER TABLE [dbo].[membership_plans] CHECK CONSTRAINT [FK_membership_plans_salons_salon_id]
GO
ALTER TABLE [dbo].[membership_subscriptions]  WITH CHECK ADD  CONSTRAINT [FK_membership_subscriptions_branches_purchase_branch_id_salon_id] FOREIGN KEY([purchase_branch_id], [salon_id])
REFERENCES [dbo].[branches] ([id], [salon_id])
GO
ALTER TABLE [dbo].[membership_subscriptions] CHECK CONSTRAINT [FK_membership_subscriptions_branches_purchase_branch_id_salon_id]
GO
ALTER TABLE [dbo].[membership_subscriptions]  WITH CHECK ADD  CONSTRAINT [FK_membership_subscriptions_customers_customer_id_salon_id] FOREIGN KEY([customer_id], [salon_id])
REFERENCES [dbo].[customers] ([id], [salon_id])
GO
ALTER TABLE [dbo].[membership_subscriptions] CHECK CONSTRAINT [FK_membership_subscriptions_customers_customer_id_salon_id]
GO
ALTER TABLE [dbo].[membership_subscriptions]  WITH CHECK ADD  CONSTRAINT [FK_membership_subscriptions_invoice_lines_purchase_invoice_line_id_salon_id_purchase_invoice_id_purchase_invoice_line_type_memb~] FOREIGN KEY([purchase_invoice_line_id], [salon_id], [purchase_invoice_id], [purchase_invoice_line_type], [membership_plan_id])
REFERENCES [dbo].[invoice_lines] ([id], [salon_id], [invoice_id], [line_type], [item_reference_id])
GO
ALTER TABLE [dbo].[membership_subscriptions] CHECK CONSTRAINT [FK_membership_subscriptions_invoice_lines_purchase_invoice_line_id_salon_id_purchase_invoice_id_purchase_invoice_line_type_memb~]
GO
ALTER TABLE [dbo].[membership_subscriptions]  WITH CHECK ADD  CONSTRAINT [FK_membership_subscriptions_membership_plans_membership_plan_id_salon_id] FOREIGN KEY([membership_plan_id], [salon_id])
REFERENCES [dbo].[membership_plans] ([id], [salon_id])
GO
ALTER TABLE [dbo].[membership_subscriptions] CHECK CONSTRAINT [FK_membership_subscriptions_membership_plans_membership_plan_id_salon_id]
GO
ALTER TABLE [dbo].[membership_subscriptions]  WITH CHECK ADD  CONSTRAINT [FK_membership_subscriptions_membership_subscriptions_renewed_from_subscription_id_salon_id_customer_id_membership_plan_id] FOREIGN KEY([renewed_from_subscription_id], [salon_id], [customer_id], [membership_plan_id])
REFERENCES [dbo].[membership_subscriptions] ([id], [salon_id], [customer_id], [membership_plan_id])
GO
ALTER TABLE [dbo].[membership_subscriptions] CHECK CONSTRAINT [FK_membership_subscriptions_membership_subscriptions_renewed_from_subscription_id_salon_id_customer_id_membership_plan_id]
GO
ALTER TABLE [dbo].[membership_subscriptions]  WITH CHECK ADD  CONSTRAINT [FK_membership_subscriptions_salon_invoices_purchase_invoice_id_salon_id_purchase_branch_id] FOREIGN KEY([purchase_invoice_id], [salon_id], [purchase_branch_id])
REFERENCES [dbo].[salon_invoices] ([id], [salon_id], [branch_id])
GO
ALTER TABLE [dbo].[membership_subscriptions] CHECK CONSTRAINT [FK_membership_subscriptions_salon_invoices_purchase_invoice_id_salon_id_purchase_branch_id]
GO
ALTER TABLE [dbo].[module_catalog]  WITH CHECK ADD  CONSTRAINT [FK_module_catalog_module_catalog_parent_module_id] FOREIGN KEY([parent_module_id])
REFERENCES [dbo].[module_catalog] ([id])
GO
ALTER TABLE [dbo].[module_catalog] CHECK CONSTRAINT [FK_module_catalog_module_catalog_parent_module_id]
GO
ALTER TABLE [dbo].[module_dependencies]  WITH CHECK ADD  CONSTRAINT [FK_module_dependencies_module_catalog_depends_on_module_id] FOREIGN KEY([depends_on_module_id])
REFERENCES [dbo].[module_catalog] ([id])
GO
ALTER TABLE [dbo].[module_dependencies] CHECK CONSTRAINT [FK_module_dependencies_module_catalog_depends_on_module_id]
GO
ALTER TABLE [dbo].[module_dependencies]  WITH CHECK ADD  CONSTRAINT [FK_module_dependencies_module_catalog_module_id] FOREIGN KEY([module_id])
REFERENCES [dbo].[module_catalog] ([id])
ON DELETE CASCADE
GO
ALTER TABLE [dbo].[module_dependencies] CHECK CONSTRAINT [FK_module_dependencies_module_catalog_module_id]
GO
ALTER TABLE [dbo].[notification_templates]  WITH CHECK ADD  CONSTRAINT [FK_notification_templates_branches_branch_id] FOREIGN KEY([branch_id])
REFERENCES [dbo].[branches] ([id])
GO
ALTER TABLE [dbo].[notification_templates] CHECK CONSTRAINT [FK_notification_templates_branches_branch_id]
GO
ALTER TABLE [dbo].[notification_templates]  WITH CHECK ADD  CONSTRAINT [FK_notification_templates_languages_language_id] FOREIGN KEY([language_id])
REFERENCES [dbo].[languages] ([id])
GO
ALTER TABLE [dbo].[notification_templates] CHECK CONSTRAINT [FK_notification_templates_languages_language_id]
GO
ALTER TABLE [dbo].[notification_templates]  WITH CHECK ADD  CONSTRAINT [FK_notification_templates_salons_salon_id] FOREIGN KEY([salon_id])
REFERENCES [dbo].[salons] ([id])
ON DELETE CASCADE
GO
ALTER TABLE [dbo].[notification_templates] CHECK CONSTRAINT [FK_notification_templates_salons_salon_id]
GO
ALTER TABLE [dbo].[payroll_entries]  WITH CHECK ADD  CONSTRAINT [FK_payroll_entries_employees_employee_id_salon_id] FOREIGN KEY([employee_id], [salon_id])
REFERENCES [dbo].[employees] ([id], [salon_id])
GO
ALTER TABLE [dbo].[payroll_entries] CHECK CONSTRAINT [FK_payroll_entries_employees_employee_id_salon_id]
GO
ALTER TABLE [dbo].[payroll_entries]  WITH CHECK ADD  CONSTRAINT [FK_payroll_entries_payroll_periods_payroll_period_id_salon_id] FOREIGN KEY([payroll_period_id], [salon_id])
REFERENCES [dbo].[payroll_periods] ([id], [salon_id])
GO
ALTER TABLE [dbo].[payroll_entries] CHECK CONSTRAINT [FK_payroll_entries_payroll_periods_payroll_period_id_salon_id]
GO
ALTER TABLE [dbo].[pos_held_bills]  WITH CHECK ADD  CONSTRAINT [FK_pos_held_bills_branches_branch_id] FOREIGN KEY([branch_id])
REFERENCES [dbo].[branches] ([id])
GO
ALTER TABLE [dbo].[pos_held_bills] CHECK CONSTRAINT [FK_pos_held_bills_branches_branch_id]
GO
ALTER TABLE [dbo].[pos_held_bills]  WITH CHECK ADD  CONSTRAINT [FK_pos_held_bills_salon_invoices_consumed_invoice_id] FOREIGN KEY([consumed_invoice_id])
REFERENCES [dbo].[salon_invoices] ([id])
GO
ALTER TABLE [dbo].[pos_held_bills] CHECK CONSTRAINT [FK_pos_held_bills_salon_invoices_consumed_invoice_id]
GO
ALTER TABLE [dbo].[pos_held_bills]  WITH CHECK ADD  CONSTRAINT [FK_pos_held_bills_salons_salon_id] FOREIGN KEY([salon_id])
REFERENCES [dbo].[salons] ([id])
GO
ALTER TABLE [dbo].[pos_held_bills] CHECK CONSTRAINT [FK_pos_held_bills_salons_salon_id]
GO
ALTER TABLE [dbo].[product_barcodes]  WITH CHECK ADD  CONSTRAINT [FK_product_barcodes_products_product_id_salon_id] FOREIGN KEY([product_id], [salon_id])
REFERENCES [dbo].[products] ([id], [salon_id])
GO
ALTER TABLE [dbo].[product_barcodes] CHECK CONSTRAINT [FK_product_barcodes_products_product_id_salon_id]
GO
ALTER TABLE [dbo].[products]  WITH CHECK ADD  CONSTRAINT [FK_products_salons_salon_id] FOREIGN KEY([salon_id])
REFERENCES [dbo].[salons] ([id])
GO
ALTER TABLE [dbo].[products] CHECK CONSTRAINT [FK_products_salons_salon_id]
GO
ALTER TABLE [dbo].[purchase_order_lines]  WITH CHECK ADD  CONSTRAINT [FK_purchase_order_lines_products_product_id_salon_id] FOREIGN KEY([product_id], [salon_id])
REFERENCES [dbo].[products] ([id], [salon_id])
GO
ALTER TABLE [dbo].[purchase_order_lines] CHECK CONSTRAINT [FK_purchase_order_lines_products_product_id_salon_id]
GO
ALTER TABLE [dbo].[purchase_order_lines]  WITH CHECK ADD  CONSTRAINT [FK_purchase_order_lines_purchase_orders_purchase_order_id_salon_id] FOREIGN KEY([purchase_order_id], [salon_id])
REFERENCES [dbo].[purchase_orders] ([id], [salon_id])
GO
ALTER TABLE [dbo].[purchase_order_lines] CHECK CONSTRAINT [FK_purchase_order_lines_purchase_orders_purchase_order_id_salon_id]
GO
ALTER TABLE [dbo].[purchase_order_status_history]  WITH CHECK ADD  CONSTRAINT [FK_purchase_order_status_history_purchase_orders_purchase_order_id_salon_id] FOREIGN KEY([purchase_order_id], [salon_id])
REFERENCES [dbo].[purchase_orders] ([id], [salon_id])
GO
ALTER TABLE [dbo].[purchase_order_status_history] CHECK CONSTRAINT [FK_purchase_order_status_history_purchase_orders_purchase_order_id_salon_id]
GO
ALTER TABLE [dbo].[purchase_orders]  WITH CHECK ADD  CONSTRAINT [FK_purchase_orders_branches_branch_id_salon_id] FOREIGN KEY([branch_id], [salon_id])
REFERENCES [dbo].[branches] ([id], [salon_id])
GO
ALTER TABLE [dbo].[purchase_orders] CHECK CONSTRAINT [FK_purchase_orders_branches_branch_id_salon_id]
GO
ALTER TABLE [dbo].[purchase_orders]  WITH CHECK ADD  CONSTRAINT [FK_purchase_orders_salons_salon_id] FOREIGN KEY([salon_id])
REFERENCES [dbo].[salons] ([id])
GO
ALTER TABLE [dbo].[purchase_orders] CHECK CONSTRAINT [FK_purchase_orders_salons_salon_id]
GO
ALTER TABLE [dbo].[purchase_orders]  WITH CHECK ADD  CONSTRAINT [FK_purchase_orders_suppliers_supplier_id_salon_id] FOREIGN KEY([supplier_id], [salon_id])
REFERENCES [dbo].[suppliers] ([id], [salon_id])
GO
ALTER TABLE [dbo].[purchase_orders] CHECK CONSTRAINT [FK_purchase_orders_suppliers_supplier_id_salon_id]
GO
ALTER TABLE [dbo].[role_permissions]  WITH CHECK ADD  CONSTRAINT [FK_role_permissions_permissions_permission_id] FOREIGN KEY([permission_id])
REFERENCES [dbo].[permissions] ([id])
GO
ALTER TABLE [dbo].[role_permissions] CHECK CONSTRAINT [FK_role_permissions_permissions_permission_id]
GO
ALTER TABLE [dbo].[role_permissions]  WITH CHECK ADD  CONSTRAINT [FK_role_permissions_roles_role_id] FOREIGN KEY([role_id])
REFERENCES [dbo].[roles] ([id])
ON DELETE CASCADE
GO
ALTER TABLE [dbo].[role_permissions] CHECK CONSTRAINT [FK_role_permissions_roles_role_id]
GO
ALTER TABLE [dbo].[roles]  WITH CHECK ADD  CONSTRAINT [FK_roles_salons_salon_id] FOREIGN KEY([salon_id])
REFERENCES [dbo].[salons] ([id])
GO
ALTER TABLE [dbo].[roles] CHECK CONSTRAINT [FK_roles_salons_salon_id]
GO
ALTER TABLE [dbo].[sales_return_lines]  WITH CHECK ADD  CONSTRAINT [FK_sales_return_lines_invoice_lines_invoice_line_id_salon_id_invoice_id] FOREIGN KEY([invoice_line_id], [salon_id], [invoice_id])
REFERENCES [dbo].[invoice_lines] ([id], [salon_id], [invoice_id])
GO
ALTER TABLE [dbo].[sales_return_lines] CHECK CONSTRAINT [FK_sales_return_lines_invoice_lines_invoice_line_id_salon_id_invoice_id]
GO
ALTER TABLE [dbo].[sales_return_lines]  WITH CHECK ADD  CONSTRAINT [FK_sales_return_lines_sales_returns_sales_return_id_salon_id_branch_id_invoice_id] FOREIGN KEY([sales_return_id], [salon_id], [branch_id], [invoice_id])
REFERENCES [dbo].[sales_returns] ([id], [salon_id], [branch_id], [invoice_id])
GO
ALTER TABLE [dbo].[sales_return_lines] CHECK CONSTRAINT [FK_sales_return_lines_sales_returns_sales_return_id_salon_id_branch_id_invoice_id]
GO
ALTER TABLE [dbo].[sales_return_status_history]  WITH CHECK ADD  CONSTRAINT [FK_sales_return_status_history_sales_returns_sales_return_id_salon_id_branch_id] FOREIGN KEY([sales_return_id], [salon_id], [branch_id])
REFERENCES [dbo].[sales_returns] ([id], [salon_id], [branch_id])
GO
ALTER TABLE [dbo].[sales_return_status_history] CHECK CONSTRAINT [FK_sales_return_status_history_sales_returns_sales_return_id_salon_id_branch_id]
GO
ALTER TABLE [dbo].[sales_returns]  WITH CHECK ADD  CONSTRAINT [FK_sales_returns_salon_invoices_invoice_id_salon_id_branch_id] FOREIGN KEY([invoice_id], [salon_id], [branch_id])
REFERENCES [dbo].[salon_invoices] ([id], [salon_id], [branch_id])
GO
ALTER TABLE [dbo].[sales_returns] CHECK CONSTRAINT [FK_sales_returns_salon_invoices_invoice_id_salon_id_branch_id]
GO
ALTER TABLE [dbo].[salon_invoices]  WITH CHECK ADD  CONSTRAINT [FK_salon_invoices_appointments_appointment_id_salon_id_branch_id] FOREIGN KEY([appointment_id], [salon_id], [branch_id])
REFERENCES [dbo].[appointments] ([id], [salon_id], [branch_id])
GO
ALTER TABLE [dbo].[salon_invoices] CHECK CONSTRAINT [FK_salon_invoices_appointments_appointment_id_salon_id_branch_id]
GO
ALTER TABLE [dbo].[salon_invoices]  WITH CHECK ADD  CONSTRAINT [FK_salon_invoices_branches_branch_id_salon_id] FOREIGN KEY([branch_id], [salon_id])
REFERENCES [dbo].[branches] ([id], [salon_id])
GO
ALTER TABLE [dbo].[salon_invoices] CHECK CONSTRAINT [FK_salon_invoices_branches_branch_id_salon_id]
GO
ALTER TABLE [dbo].[salon_invoices]  WITH CHECK ADD  CONSTRAINT [FK_salon_invoices_customers_customer_id_salon_id] FOREIGN KEY([customer_id], [salon_id])
REFERENCES [dbo].[customers] ([id], [salon_id])
GO
ALTER TABLE [dbo].[salon_invoices] CHECK CONSTRAINT [FK_salon_invoices_customers_customer_id_salon_id]
GO
ALTER TABLE [dbo].[salon_invoices]  WITH CHECK ADD  CONSTRAINT [FK_salon_invoices_salons_salon_id] FOREIGN KEY([salon_id])
REFERENCES [dbo].[salons] ([id])
GO
ALTER TABLE [dbo].[salon_invoices] CHECK CONSTRAINT [FK_salon_invoices_salons_salon_id]
GO
ALTER TABLE [dbo].[salon_languages]  WITH CHECK ADD  CONSTRAINT [FK_salon_languages_languages_language_id] FOREIGN KEY([language_id])
REFERENCES [dbo].[languages] ([id])
GO
ALTER TABLE [dbo].[salon_languages] CHECK CONSTRAINT [FK_salon_languages_languages_language_id]
GO
ALTER TABLE [dbo].[salon_languages]  WITH CHECK ADD  CONSTRAINT [FK_salon_languages_salons_salon_id] FOREIGN KEY([salon_id])
REFERENCES [dbo].[salons] ([id])
ON DELETE CASCADE
GO
ALTER TABLE [dbo].[salon_languages] CHECK CONSTRAINT [FK_salon_languages_salons_salon_id]
GO
ALTER TABLE [dbo].[salon_module_entitlements]  WITH CHECK ADD  CONSTRAINT [FK_salon_module_entitlements_module_catalog_module_id] FOREIGN KEY([module_id])
REFERENCES [dbo].[module_catalog] ([id])
GO
ALTER TABLE [dbo].[salon_module_entitlements] CHECK CONSTRAINT [FK_salon_module_entitlements_module_catalog_module_id]
GO
ALTER TABLE [dbo].[salon_module_entitlements]  WITH CHECK ADD  CONSTRAINT [FK_salon_module_entitlements_salons_salon_id] FOREIGN KEY([salon_id])
REFERENCES [dbo].[salons] ([id])
ON DELETE CASCADE
GO
ALTER TABLE [dbo].[salon_module_entitlements] CHECK CONSTRAINT [FK_salon_module_entitlements_salons_salon_id]
GO
ALTER TABLE [dbo].[salon_module_settings]  WITH CHECK ADD  CONSTRAINT [FK_salon_module_settings_module_catalog_module_id] FOREIGN KEY([module_id])
REFERENCES [dbo].[module_catalog] ([id])
GO
ALTER TABLE [dbo].[salon_module_settings] CHECK CONSTRAINT [FK_salon_module_settings_module_catalog_module_id]
GO
ALTER TABLE [dbo].[salon_module_settings]  WITH CHECK ADD  CONSTRAINT [FK_salon_module_settings_salons_salon_id] FOREIGN KEY([salon_id])
REFERENCES [dbo].[salons] ([id])
ON DELETE CASCADE
GO
ALTER TABLE [dbo].[salon_module_settings] CHECK CONSTRAINT [FK_salon_module_settings_salons_salon_id]
GO
ALTER TABLE [dbo].[salon_payment_methods]  WITH CHECK ADD  CONSTRAINT [FK_salon_payment_methods_payment_method_catalog_payment_method_id] FOREIGN KEY([payment_method_id])
REFERENCES [dbo].[payment_method_catalog] ([id])
GO
ALTER TABLE [dbo].[salon_payment_methods] CHECK CONSTRAINT [FK_salon_payment_methods_payment_method_catalog_payment_method_id]
GO
ALTER TABLE [dbo].[salon_payment_methods]  WITH CHECK ADD  CONSTRAINT [FK_salon_payment_methods_salons_salon_id] FOREIGN KEY([salon_id])
REFERENCES [dbo].[salons] ([id])
ON DELETE CASCADE
GO
ALTER TABLE [dbo].[salon_payment_methods] CHECK CONSTRAINT [FK_salon_payment_methods_salons_salon_id]
GO
ALTER TABLE [dbo].[salon_setting_values]  WITH CHECK ADD  CONSTRAINT [FK_salon_setting_values_salons_salon_id] FOREIGN KEY([salon_id])
REFERENCES [dbo].[salons] ([id])
ON DELETE CASCADE
GO
ALTER TABLE [dbo].[salon_setting_values] CHECK CONSTRAINT [FK_salon_setting_values_salons_salon_id]
GO
ALTER TABLE [dbo].[salon_setting_values]  WITH CHECK ADD  CONSTRAINT [FK_salon_setting_values_setting_definitions_setting_definition_id] FOREIGN KEY([setting_definition_id])
REFERENCES [dbo].[setting_definitions] ([id])
GO
ALTER TABLE [dbo].[salon_setting_values] CHECK CONSTRAINT [FK_salon_setting_values_setting_definitions_setting_definition_id]
GO
ALTER TABLE [dbo].[salon_settings]  WITH CHECK ADD  CONSTRAINT [FK_salon_settings_salons_salon_id] FOREIGN KEY([salon_id])
REFERENCES [dbo].[salons] ([id])
ON DELETE CASCADE
GO
ALTER TABLE [dbo].[salon_settings] CHECK CONSTRAINT [FK_salon_settings_salons_salon_id]
GO
ALTER TABLE [dbo].[salons]  WITH CHECK ADD  CONSTRAINT [FK_salons_country_profiles_country_profile_id] FOREIGN KEY([country_profile_id])
REFERENCES [dbo].[country_profiles] ([id])
GO
ALTER TABLE [dbo].[salons] CHECK CONSTRAINT [FK_salons_country_profiles_country_profile_id]
GO
ALTER TABLE [dbo].[service_categories]  WITH CHECK ADD  CONSTRAINT [FK_service_categories_salons_salon_id] FOREIGN KEY([salon_id])
REFERENCES [dbo].[salons] ([id])
GO
ALTER TABLE [dbo].[service_categories] CHECK CONSTRAINT [FK_service_categories_salons_salon_id]
GO
ALTER TABLE [dbo].[service_package_items]  WITH CHECK ADD  CONSTRAINT [FK_service_package_items_service_packages_service_package_id_salon_id] FOREIGN KEY([service_package_id], [salon_id])
REFERENCES [dbo].[service_packages] ([id], [salon_id])
GO
ALTER TABLE [dbo].[service_package_items] CHECK CONSTRAINT [FK_service_package_items_service_packages_service_package_id_salon_id]
GO
ALTER TABLE [dbo].[service_package_items]  WITH CHECK ADD  CONSTRAINT [FK_service_package_items_services_service_id_salon_id] FOREIGN KEY([service_id], [salon_id])
REFERENCES [dbo].[services] ([id], [salon_id])
GO
ALTER TABLE [dbo].[service_package_items] CHECK CONSTRAINT [FK_service_package_items_services_service_id_salon_id]
GO
ALTER TABLE [dbo].[service_packages]  WITH CHECK ADD  CONSTRAINT [FK_service_packages_salons_salon_id] FOREIGN KEY([salon_id])
REFERENCES [dbo].[salons] ([id])
GO
ALTER TABLE [dbo].[service_packages] CHECK CONSTRAINT [FK_service_packages_salons_salon_id]
GO
ALTER TABLE [dbo].[services]  WITH CHECK ADD  CONSTRAINT [FK_services_salons_salon_id] FOREIGN KEY([salon_id])
REFERENCES [dbo].[salons] ([id])
GO
ALTER TABLE [dbo].[services] CHECK CONSTRAINT [FK_services_salons_salon_id]
GO
ALTER TABLE [dbo].[services]  WITH CHECK ADD  CONSTRAINT [FK_services_service_categories_service_category_id_salon_id] FOREIGN KEY([service_category_id], [salon_id])
REFERENCES [dbo].[service_categories] ([id], [salon_id])
GO
ALTER TABLE [dbo].[services] CHECK CONSTRAINT [FK_services_service_categories_service_category_id_salon_id]
GO
ALTER TABLE [dbo].[stock_movements]  WITH CHECK ADD  CONSTRAINT [FK_stock_movements_branches_branch_id_salon_id] FOREIGN KEY([branch_id], [salon_id])
REFERENCES [dbo].[branches] ([id], [salon_id])
GO
ALTER TABLE [dbo].[stock_movements] CHECK CONSTRAINT [FK_stock_movements_branches_branch_id_salon_id]
GO
ALTER TABLE [dbo].[stock_movements]  WITH CHECK ADD  CONSTRAINT [FK_stock_movements_products_product_id_salon_id] FOREIGN KEY([product_id], [salon_id])
REFERENCES [dbo].[products] ([id], [salon_id])
GO
ALTER TABLE [dbo].[stock_movements] CHECK CONSTRAINT [FK_stock_movements_products_product_id_salon_id]
GO
ALTER TABLE [dbo].[stock_movements]  WITH CHECK ADD  CONSTRAINT [FK_stock_movements_stock_transactions_stock_transaction_id_salon_id_branch_id] FOREIGN KEY([stock_transaction_id], [salon_id], [branch_id])
REFERENCES [dbo].[stock_transactions] ([id], [salon_id], [branch_id])
GO
ALTER TABLE [dbo].[stock_movements] CHECK CONSTRAINT [FK_stock_movements_stock_transactions_stock_transaction_id_salon_id_branch_id]
GO
ALTER TABLE [dbo].[stock_transactions]  WITH CHECK ADD  CONSTRAINT [FK_stock_transactions_branches_branch_id_salon_id] FOREIGN KEY([branch_id], [salon_id])
REFERENCES [dbo].[branches] ([id], [salon_id])
GO
ALTER TABLE [dbo].[stock_transactions] CHECK CONSTRAINT [FK_stock_transactions_branches_branch_id_salon_id]
GO
ALTER TABLE [dbo].[stock_transactions]  WITH CHECK ADD  CONSTRAINT [FK_stock_transactions_salons_salon_id] FOREIGN KEY([salon_id])
REFERENCES [dbo].[salons] ([id])
GO
ALTER TABLE [dbo].[stock_transactions] CHECK CONSTRAINT [FK_stock_transactions_salons_salon_id]
GO
ALTER TABLE [dbo].[stock_transactions]  WITH CHECK ADD  CONSTRAINT [FK_stock_transactions_stock_transactions_reverses_transaction_id_salon_id_branch_id] FOREIGN KEY([reverses_transaction_id], [salon_id], [branch_id])
REFERENCES [dbo].[stock_transactions] ([id], [salon_id], [branch_id])
GO
ALTER TABLE [dbo].[stock_transactions] CHECK CONSTRAINT [FK_stock_transactions_stock_transactions_reverses_transaction_id_salon_id_branch_id]
GO
ALTER TABLE [dbo].[suppliers]  WITH CHECK ADD  CONSTRAINT [FK_suppliers_salons_salon_id] FOREIGN KEY([salon_id])
REFERENCES [dbo].[salons] ([id])
GO
ALTER TABLE [dbo].[suppliers] CHECK CONSTRAINT [FK_suppliers_salons_salon_id]
GO
ALTER TABLE [dbo].[tax_components]  WITH CHECK ADD  CONSTRAINT [FK_tax_components_tax_schemes_tax_scheme_id] FOREIGN KEY([tax_scheme_id])
REFERENCES [dbo].[tax_schemes] ([id])
ON DELETE CASCADE
GO
ALTER TABLE [dbo].[tax_components] CHECK CONSTRAINT [FK_tax_components_tax_schemes_tax_scheme_id]
GO
ALTER TABLE [dbo].[tax_rates]  WITH CHECK ADD  CONSTRAINT [FK_tax_rates_branches_branch_id] FOREIGN KEY([branch_id])
REFERENCES [dbo].[branches] ([id])
GO
ALTER TABLE [dbo].[tax_rates] CHECK CONSTRAINT [FK_tax_rates_branches_branch_id]
GO
ALTER TABLE [dbo].[tax_rates]  WITH CHECK ADD  CONSTRAINT [FK_tax_rates_tax_components_tax_component_id] FOREIGN KEY([tax_component_id])
REFERENCES [dbo].[tax_components] ([id])
ON DELETE CASCADE
GO
ALTER TABLE [dbo].[tax_rates] CHECK CONSTRAINT [FK_tax_rates_tax_components_tax_component_id]
GO
ALTER TABLE [dbo].[tax_schemes]  WITH CHECK ADD  CONSTRAINT [FK_tax_schemes_salons_salon_id] FOREIGN KEY([salon_id])
REFERENCES [dbo].[salons] ([id])
ON DELETE CASCADE
GO
ALTER TABLE [dbo].[tax_schemes] CHECK CONSTRAINT [FK_tax_schemes_salons_salon_id]
GO
ALTER TABLE [dbo].[user_branch_access]  WITH CHECK ADD  CONSTRAINT [FK_user_branch_access_app_users_user_id] FOREIGN KEY([user_id])
REFERENCES [dbo].[app_users] ([id])
ON DELETE CASCADE
GO
ALTER TABLE [dbo].[user_branch_access] CHECK CONSTRAINT [FK_user_branch_access_app_users_user_id]
GO
ALTER TABLE [dbo].[user_branch_access]  WITH CHECK ADD  CONSTRAINT [FK_user_branch_access_branches_branch_id] FOREIGN KEY([branch_id])
REFERENCES [dbo].[branches] ([id])
GO
ALTER TABLE [dbo].[user_branch_access] CHECK CONSTRAINT [FK_user_branch_access_branches_branch_id]
GO
ALTER TABLE [dbo].[user_role_assignments]  WITH CHECK ADD  CONSTRAINT [FK_user_role_assignments_app_users_user_id_salon_id] FOREIGN KEY([user_id], [salon_id])
REFERENCES [dbo].[app_users] ([id], [salon_id])
GO
ALTER TABLE [dbo].[user_role_assignments] CHECK CONSTRAINT [FK_user_role_assignments_app_users_user_id_salon_id]
GO
ALTER TABLE [dbo].[user_role_assignments]  WITH CHECK ADD  CONSTRAINT [FK_user_role_assignments_branches_branch_id_salon_id] FOREIGN KEY([branch_id], [salon_id])
REFERENCES [dbo].[branches] ([id], [salon_id])
GO
ALTER TABLE [dbo].[user_role_assignments] CHECK CONSTRAINT [FK_user_role_assignments_branches_branch_id_salon_id]
GO
ALTER TABLE [dbo].[user_role_assignments]  WITH CHECK ADD  CONSTRAINT [FK_user_role_assignments_roles_role_id_salon_id] FOREIGN KEY([role_id], [salon_id])
REFERENCES [dbo].[roles] ([id], [salon_id])
GO
ALTER TABLE [dbo].[user_role_assignments] CHECK CONSTRAINT [FK_user_role_assignments_roles_role_id_salon_id]
GO
ALTER TABLE [dbo].[user_role_assignments]  WITH CHECK ADD  CONSTRAINT [FK_user_role_assignments_salons_salon_id] FOREIGN KEY([salon_id])
REFERENCES [dbo].[salons] ([id])
GO
ALTER TABLE [dbo].[user_role_assignments] CHECK CONSTRAINT [FK_user_role_assignments_salons_salon_id]
GO
ALTER TABLE [dbo].[appointment_service_employees]  WITH CHECK ADD  CONSTRAINT [ck_appointment_service_employees_contribution_method] CHECK  (([contribution_method]='INDIVIDUAL' OR [contribution_method]='ROLE_BASED' OR [contribution_method]='PERCENTAGE'))
GO
ALTER TABLE [dbo].[appointment_service_employees] CHECK CONSTRAINT [ck_appointment_service_employees_contribution_method]
GO
ALTER TABLE [dbo].[appointment_service_employees]  WITH CHECK ADD  CONSTRAINT [ck_appointment_service_employees_contribution_value] CHECK  (([contribution_value] IS NULL OR [contribution_value]>=(0) AND [contribution_value]<=(100)))
GO
ALTER TABLE [dbo].[appointment_service_employees] CHECK CONSTRAINT [ck_appointment_service_employees_contribution_value]
GO
ALTER TABLE [dbo].[appointment_service_employees]  WITH CHECK ADD  CONSTRAINT [ck_appointment_service_employees_percentage_required] CHECK  (([contribution_method]<>'PERCENTAGE' OR [contribution_value] IS NOT NULL))
GO
ALTER TABLE [dbo].[appointment_service_employees] CHECK CONSTRAINT [ck_appointment_service_employees_percentage_required]
GO
ALTER TABLE [dbo].[appointment_service_employees]  WITH CHECK ADD  CONSTRAINT [ck_appointment_service_employees_time] CHECK  (([assigned_start_at_utc]<[assigned_end_at_utc]))
GO
ALTER TABLE [dbo].[appointment_service_employees] CHECK CONSTRAINT [ck_appointment_service_employees_time]
GO
ALTER TABLE [dbo].[appointment_services]  WITH CHECK ADD  CONSTRAINT [ck_appointment_services_display_order] CHECK  (([display_order]>=(0) AND [display_order]<=(9999)))
GO
ALTER TABLE [dbo].[appointment_services] CHECK CONSTRAINT [ck_appointment_services_display_order]
GO
ALTER TABLE [dbo].[appointment_services]  WITH CHECK ADD  CONSTRAINT [ck_appointment_services_duration] CHECK  (([duration_minutes_snapshot]>=(5) AND [duration_minutes_snapshot]<=(720)))
GO
ALTER TABLE [dbo].[appointment_services] CHECK CONSTRAINT [ck_appointment_services_duration]
GO
ALTER TABLE [dbo].[appointment_services]  WITH CHECK ADD  CONSTRAINT [ck_appointment_services_price] CHECK  (([unit_price_snapshot]>=(0)))
GO
ALTER TABLE [dbo].[appointment_services] CHECK CONSTRAINT [ck_appointment_services_price]
GO
ALTER TABLE [dbo].[appointment_services]  WITH CHECK ADD  CONSTRAINT [ck_appointment_services_quantity] CHECK  (([quantity]>=(1) AND [quantity]<=(999)))
GO
ALTER TABLE [dbo].[appointment_services] CHECK CONSTRAINT [ck_appointment_services_quantity]
GO
ALTER TABLE [dbo].[appointment_services]  WITH CHECK ADD  CONSTRAINT [ck_appointment_services_status] CHECK  (([status]='CANCELLED' OR [status]='COMPLETED' OR [status]='IN_SERVICE' OR [status]='PENDING'))
GO
ALTER TABLE [dbo].[appointment_services] CHECK CONSTRAINT [ck_appointment_services_status]
GO
ALTER TABLE [dbo].[appointment_services]  WITH CHECK ADD  CONSTRAINT [ck_appointment_services_time] CHECK  (([line_start_at_utc]<[line_end_at_utc]))
GO
ALTER TABLE [dbo].[appointment_services] CHECK CONSTRAINT [ck_appointment_services_time]
GO
ALTER TABLE [dbo].[appointment_status_history]  WITH CHECK ADD  CONSTRAINT [ck_appointment_status_history_from_status] CHECK  (([from_status] IS NULL OR ([from_status]='NO_SHOW' OR [from_status]='CANCELLED' OR [from_status]='COMPLETED' OR [from_status]='IN_SERVICE' OR [from_status]='CHECKED_IN' OR [from_status]='CONFIRMED' OR [from_status]='BOOKED')))
GO
ALTER TABLE [dbo].[appointment_status_history] CHECK CONSTRAINT [ck_appointment_status_history_from_status]
GO
ALTER TABLE [dbo].[appointment_status_history]  WITH CHECK ADD  CONSTRAINT [ck_appointment_status_history_to_status] CHECK  (([to_status]='NO_SHOW' OR [to_status]='CANCELLED' OR [to_status]='COMPLETED' OR [to_status]='IN_SERVICE' OR [to_status]='CHECKED_IN' OR [to_status]='CONFIRMED' OR [to_status]='BOOKED'))
GO
ALTER TABLE [dbo].[appointment_status_history] CHECK CONSTRAINT [ck_appointment_status_history_to_status]
GO
ALTER TABLE [dbo].[appointments]  WITH CHECK ADD  CONSTRAINT [ck_salon_appointments_cancelled_timestamp] CHECK  (([status]<>'CANCELLED' OR [cancelled_at_utc] IS NOT NULL AND [cancellation_reason] IS NOT NULL))
GO
ALTER TABLE [dbo].[appointments] CHECK CONSTRAINT [ck_salon_appointments_cancelled_timestamp]
GO
ALTER TABLE [dbo].[appointments]  WITH CHECK ADD  CONSTRAINT [ck_salon_appointments_completed_timestamp] CHECK  (([status]<>'COMPLETED' OR [completed_at_utc] IS NOT NULL))
GO
ALTER TABLE [dbo].[appointments] CHECK CONSTRAINT [ck_salon_appointments_completed_timestamp]
GO
ALTER TABLE [dbo].[appointments]  WITH CHECK ADD  CONSTRAINT [ck_salon_appointments_guest_identity] CHECK  (([customer_id] IS NOT NULL OR [source]='WALK_IN' AND [guest_name] IS NOT NULL AND len(ltrim(rtrim([guest_name])))>(0)))
GO
ALTER TABLE [dbo].[appointments] CHECK CONSTRAINT [ck_salon_appointments_guest_identity]
GO
ALTER TABLE [dbo].[appointments]  WITH CHECK ADD  CONSTRAINT [ck_salon_appointments_source] CHECK  (([source]='ONLINE_BOOKING' OR [source]='CUSTOMER_APP' OR [source]='WALK_IN' OR [source]='ADMIN'))
GO
ALTER TABLE [dbo].[appointments] CHECK CONSTRAINT [ck_salon_appointments_source]
GO
ALTER TABLE [dbo].[appointments]  WITH CHECK ADD  CONSTRAINT [ck_salon_appointments_status] CHECK  (([status]='NO_SHOW' OR [status]='CANCELLED' OR [status]='COMPLETED' OR [status]='IN_SERVICE' OR [status]='CHECKED_IN' OR [status]='CONFIRMED' OR [status]='BOOKED'))
GO
ALTER TABLE [dbo].[appointments] CHECK CONSTRAINT [ck_salon_appointments_status]
GO
ALTER TABLE [dbo].[appointments]  WITH CHECK ADD  CONSTRAINT [ck_salon_appointments_time] CHECK  (([start_at_utc]<[end_at_utc]))
GO
ALTER TABLE [dbo].[appointments] CHECK CONSTRAINT [ck_salon_appointments_time]
GO
ALTER TABLE [dbo].[attendance_records]  WITH CHECK ADD  CONSTRAINT [ck_attendance_records_minutes] CHECK  (([scheduled_minutes]>=(0) AND [scheduled_minutes]<=(1440) AND ([worked_minutes]>=(0) AND [worked_minutes]<=(1440)) AND ([break_minutes]>=(0) AND [break_minutes]<=(1440)) AND ([late_minutes]>=(0) AND [late_minutes]<=(1440)) AND ([overtime_minutes]>=(0) AND [overtime_minutes]<=(1440))))
GO
ALTER TABLE [dbo].[attendance_records] CHECK CONSTRAINT [ck_attendance_records_minutes]
GO
ALTER TABLE [dbo].[attendance_records]  WITH CHECK ADD  CONSTRAINT [ck_attendance_records_source] CHECK  (([source]='IMPORT' OR [source]='CLOCK' OR [source]='MANUAL'))
GO
ALTER TABLE [dbo].[attendance_records] CHECK CONSTRAINT [ck_attendance_records_source]
GO
ALTER TABLE [dbo].[attendance_records]  WITH CHECK ADD  CONSTRAINT [ck_attendance_records_status] CHECK  (([status]='HALF_DAY' OR [status]='LEAVE' OR [status]='ABSENT' OR [status]='PRESENT'))
GO
ALTER TABLE [dbo].[attendance_records] CHECK CONSTRAINT [ck_attendance_records_status]
GO
ALTER TABLE [dbo].[attendance_records]  WITH CHECK ADD  CONSTRAINT [ck_attendance_records_times] CHECK  (([check_out_at_utc] IS NULL OR [check_in_at_utc] IS NOT NULL AND [check_out_at_utc]>=[check_in_at_utc]))
GO
ALTER TABLE [dbo].[attendance_records] CHECK CONSTRAINT [ck_attendance_records_times]
GO
ALTER TABLE [dbo].[branch_membership_plans]  WITH CHECK ADD  CONSTRAINT [ck_branch_membership_plans_price] CHECK  (([override_price] IS NULL OR [override_price]>=(0)))
GO
ALTER TABLE [dbo].[branch_membership_plans] CHECK CONSTRAINT [ck_branch_membership_plans_price]
GO
ALTER TABLE [dbo].[branch_product_settings]  WITH CHECK ADD  CONSTRAINT [ck_branch_product_override_price] CHECK  (([override_price] IS NULL OR [override_price]>=(0)))
GO
ALTER TABLE [dbo].[branch_product_settings] CHECK CONSTRAINT [ck_branch_product_override_price]
GO
ALTER TABLE [dbo].[branch_product_settings]  WITH CHECK ADD  CONSTRAINT [ck_branch_product_reorder_level] CHECK  (([reorder_level]>=(0)))
GO
ALTER TABLE [dbo].[branch_product_settings] CHECK CONSTRAINT [ck_branch_product_reorder_level]
GO
ALTER TABLE [dbo].[branch_service_packages]  WITH CHECK ADD  CONSTRAINT [ck_branch_service_packages_dates] CHECK  (([available_to] IS NULL OR [available_from] IS NULL OR [available_to]>=[available_from]))
GO
ALTER TABLE [dbo].[branch_service_packages] CHECK CONSTRAINT [ck_branch_service_packages_dates]
GO
ALTER TABLE [dbo].[branch_service_packages]  WITH CHECK ADD  CONSTRAINT [ck_branch_service_packages_price] CHECK  (([override_price] IS NULL OR [override_price]>=(0)))
GO
ALTER TABLE [dbo].[branch_service_packages] CHECK CONSTRAINT [ck_branch_service_packages_price]
GO
ALTER TABLE [dbo].[branch_service_price_overrides]  WITH CHECK ADD  CONSTRAINT [ck_branch_service_price_overrides_dates] CHECK  (([effective_to] IS NULL OR [effective_to]>=[effective_from]))
GO
ALTER TABLE [dbo].[branch_service_price_overrides] CHECK CONSTRAINT [ck_branch_service_price_overrides_dates]
GO
ALTER TABLE [dbo].[branch_service_price_overrides]  WITH CHECK ADD  CONSTRAINT [ck_branch_service_price_overrides_price] CHECK  (([price]>=(0)))
GO
ALTER TABLE [dbo].[branch_service_price_overrides] CHECK CONSTRAINT [ck_branch_service_price_overrides_price]
GO
ALTER TABLE [dbo].[branch_settings]  WITH CHECK ADD  CONSTRAINT [ck_branch_settings_currency_decimal_digits] CHECK  (([currency_decimal_digits] IS NULL OR [currency_decimal_digits]>=(0) AND [currency_decimal_digits]<=(4)))
GO
ALTER TABLE [dbo].[branch_settings] CHECK CONSTRAINT [ck_branch_settings_currency_decimal_digits]
GO
ALTER TABLE [dbo].[branch_settings]  WITH CHECK ADD  CONSTRAINT [ck_branch_settings_rounding_decimal_digits] CHECK  (([invoice_rounding_decimal_digits] IS NULL OR [invoice_rounding_decimal_digits]>=(0) AND [invoice_rounding_decimal_digits]<=(4)))
GO
ALTER TABLE [dbo].[branch_settings] CHECK CONSTRAINT [ck_branch_settings_rounding_decimal_digits]
GO
ALTER TABLE [dbo].[branch_stock_balances]  WITH CHECK ADD  CONSTRAINT [ck_branch_stock_average_cost] CHECK  (([average_cost]>=(0)))
GO
ALTER TABLE [dbo].[branch_stock_balances] CHECK CONSTRAINT [ck_branch_stock_average_cost]
GO
ALTER TABLE [dbo].[branch_stock_balances]  WITH CHECK ADD  CONSTRAINT [ck_branch_stock_on_hand] CHECK  (([quantity_on_hand]>=(0)))
GO
ALTER TABLE [dbo].[branch_stock_balances] CHECK CONSTRAINT [ck_branch_stock_on_hand]
GO
ALTER TABLE [dbo].[branch_stock_balances]  WITH CHECK ADD  CONSTRAINT [ck_branch_stock_reserved] CHECK  (([quantity_reserved]>=(0)))
GO
ALTER TABLE [dbo].[branch_stock_balances] CHECK CONSTRAINT [ck_branch_stock_reserved]
GO
ALTER TABLE [dbo].[branch_stock_balances]  WITH CHECK ADD  CONSTRAINT [ck_branch_stock_reserved_not_exceed_on_hand] CHECK  (([quantity_reserved]<=[quantity_on_hand]))
GO
ALTER TABLE [dbo].[branch_stock_balances] CHECK CONSTRAINT [ck_branch_stock_reserved_not_exceed_on_hand]
GO
ALTER TABLE [dbo].[branches]  WITH CHECK ADD  CONSTRAINT [ck_branches_pos_no] CHECK  (([pos_no]>(0)))
GO
ALTER TABLE [dbo].[branches] CHECK CONSTRAINT [ck_branches_pos_no]
GO
ALTER TABLE [dbo].[cash_register_sessions]  WITH CHECK ADD  CONSTRAINT [ck_cash_register_sessions_approval] CHECK  (([approval_status]='APPROVED' OR [approval_status]='PENDING' OR [approval_status]='NOT_REQUIRED'))
GO
ALTER TABLE [dbo].[cash_register_sessions] CHECK CONSTRAINT [ck_cash_register_sessions_approval]
GO
ALTER TABLE [dbo].[cash_register_sessions]  WITH CHECK ADD  CONSTRAINT [ck_cash_register_sessions_opening_float] CHECK  (([opening_float_amount]>=(0)))
GO
ALTER TABLE [dbo].[cash_register_sessions] CHECK CONSTRAINT [ck_cash_register_sessions_opening_float]
GO
ALTER TABLE [dbo].[cash_register_sessions]  WITH CHECK ADD  CONSTRAINT [ck_cash_register_sessions_status] CHECK  (([status]='CLOSED' OR [status]='OPEN'))
GO
ALTER TABLE [dbo].[cash_register_sessions] CHECK CONSTRAINT [ck_cash_register_sessions_status]
GO
ALTER TABLE [dbo].[commission_rules]  WITH CHECK ADD  CONSTRAINT [ck_commission_rules_applies_to] CHECK  (([applies_to]='ALL' OR [applies_to]='PRODUCT' OR [applies_to]='SERVICE'))
GO
ALTER TABLE [dbo].[commission_rules] CHECK CONSTRAINT [ck_commission_rules_applies_to]
GO
ALTER TABLE [dbo].[commission_rules]  WITH CHECK ADD  CONSTRAINT [ck_commission_rules_basis] CHECK  (([basis]='NET_AFTER_TAX' OR [basis]='NET_BEFORE_TAX' OR [basis]='GROSS'))
GO
ALTER TABLE [dbo].[commission_rules] CHECK CONSTRAINT [ck_commission_rules_basis]
GO
ALTER TABLE [dbo].[commission_rules]  WITH CHECK ADD  CONSTRAINT [ck_commission_rules_dates] CHECK  (([effective_to] IS NULL OR [effective_to]>=[effective_from]))
GO
ALTER TABLE [dbo].[commission_rules] CHECK CONSTRAINT [ck_commission_rules_dates]
GO
ALTER TABLE [dbo].[commission_rules]  WITH CHECK ADD  CONSTRAINT [ck_commission_rules_method] CHECK  (([calculation_method]='FIXED' OR [calculation_method]='PERCENTAGE'))
GO
ALTER TABLE [dbo].[commission_rules] CHECK CONSTRAINT [ck_commission_rules_method]
GO
ALTER TABLE [dbo].[commission_rules]  WITH CHECK ADD  CONSTRAINT [ck_commission_rules_target] CHECK  (([applies_to]='SERVICE' AND [product_id] IS NULL OR [applies_to]='PRODUCT' AND [service_id] IS NULL OR [applies_to]='ALL' AND [service_id] IS NULL AND [product_id] IS NULL))
GO
ALTER TABLE [dbo].[commission_rules] CHECK CONSTRAINT [ck_commission_rules_target]
GO
ALTER TABLE [dbo].[commission_rules]  WITH CHECK ADD  CONSTRAINT [ck_commission_rules_value] CHECK  (([value]>=(0) AND ([calculation_method]<>'PERCENTAGE' OR [value]<=(100))))
GO
ALTER TABLE [dbo].[commission_rules] CHECK CONSTRAINT [ck_commission_rules_value]
GO
ALTER TABLE [dbo].[customer_appointment_reviews]  WITH CHECK ADD  CONSTRAINT [CK_customer_appointment_reviews_rating] CHECK  (([rating]>=(1) AND [rating]<=(5)))
GO
ALTER TABLE [dbo].[customer_appointment_reviews] CHECK CONSTRAINT [CK_customer_appointment_reviews_rating]
GO
ALTER TABLE [dbo].[customer_favourites]  WITH CHECK ADD  CONSTRAINT [CK_customer_favourites_target_type] CHECK  (([target_type]='EMPLOYEE' OR [target_type]='SERVICE'))
GO
ALTER TABLE [dbo].[customer_favourites] CHECK CONSTRAINT [CK_customer_favourites_target_type]
GO
ALTER TABLE [dbo].[customer_offers]  WITH CHECK ADD  CONSTRAINT [CK_customer_offers_discount_type] CHECK  (([discount_type]='FIXED' OR [discount_type]='PERCENTAGE'))
GO
ALTER TABLE [dbo].[customer_offers] CHECK CONSTRAINT [CK_customer_offers_discount_type]
GO
ALTER TABLE [dbo].[customer_package_balances]  WITH CHECK ADD  CONSTRAINT [ck_customer_package_balances] CHECK  (([allowed_quantity_snapshot]>=(0) AND [consumed_quantity]>=(0) AND [expired_quantity]>=(0) AND [cancelled_quantity]>=(0) AND [remaining_quantity]>=(0) AND [allowed_quantity_snapshot]=((([consumed_quantity]+[expired_quantity])+[cancelled_quantity])+[remaining_quantity])))
GO
ALTER TABLE [dbo].[customer_package_balances] CHECK CONSTRAINT [ck_customer_package_balances]
GO
ALTER TABLE [dbo].[customer_package_usage_transactions]  WITH CHECK ADD  CONSTRAINT [ck_customer_package_usage_balance] CHECK  (([balance_before]>=(0) AND [balance_after]>=(0) AND [balance_after]=([balance_before]+[quantity_delta]) AND [quantity_delta]<>(0)))
GO
ALTER TABLE [dbo].[customer_package_usage_transactions] CHECK CONSTRAINT [ck_customer_package_usage_balance]
GO
ALTER TABLE [dbo].[customer_package_usage_transactions]  WITH CHECK ADD  CONSTRAINT [ck_customer_package_usage_delta] CHECK  ((([transaction_type]='REVERSAL' OR [transaction_type]='OPENING') AND [quantity_delta]>(0) OR ([transaction_type]='CANCEL' OR [transaction_type]='EXPIRE' OR [transaction_type]='CONSUME') AND [quantity_delta]<(0)))
GO
ALTER TABLE [dbo].[customer_package_usage_transactions] CHECK CONSTRAINT [ck_customer_package_usage_delta]
GO
ALTER TABLE [dbo].[customer_package_usage_transactions]  WITH CHECK ADD  CONSTRAINT [ck_customer_package_usage_invoice_reference] CHECK  (([invoice_line_id] IS NULL OR [invoice_id] IS NOT NULL))
GO
ALTER TABLE [dbo].[customer_package_usage_transactions] CHECK CONSTRAINT [ck_customer_package_usage_invoice_reference]
GO
ALTER TABLE [dbo].[customer_package_usage_transactions]  WITH CHECK ADD  CONSTRAINT [ck_customer_package_usage_return_reference] CHECK  (([sales_return_id] IS NULL OR [invoice_id] IS NOT NULL))
GO
ALTER TABLE [dbo].[customer_package_usage_transactions] CHECK CONSTRAINT [ck_customer_package_usage_return_reference]
GO
ALTER TABLE [dbo].[customer_package_usage_transactions]  WITH CHECK ADD  CONSTRAINT [ck_customer_package_usage_reversal] CHECK  (([transaction_type]='REVERSAL' AND [reverses_transaction_id] IS NOT NULL OR [transaction_type]<>'REVERSAL' AND [reverses_transaction_id] IS NULL))
GO
ALTER TABLE [dbo].[customer_package_usage_transactions] CHECK CONSTRAINT [ck_customer_package_usage_reversal]
GO
ALTER TABLE [dbo].[customer_package_usage_transactions]  WITH CHECK ADD  CONSTRAINT [ck_customer_package_usage_type] CHECK  (([transaction_type]='CANCEL' OR [transaction_type]='EXPIRE' OR [transaction_type]='REVERSAL' OR [transaction_type]='CONSUME' OR [transaction_type]='OPENING'))
GO
ALTER TABLE [dbo].[customer_package_usage_transactions] CHECK CONSTRAINT [ck_customer_package_usage_type]
GO
ALTER TABLE [dbo].[customer_packages]  WITH CHECK ADD  CONSTRAINT [ck_customer_packages_cancellation] CHECK  (([status]='CANCELLED' AND [cancelled_at_utc] IS NOT NULL AND [cancellation_reason] IS NOT NULL OR [status]<>'CANCELLED' AND [cancelled_at_utc] IS NULL AND [cancellation_reason] IS NULL))
GO
ALTER TABLE [dbo].[customer_packages] CHECK CONSTRAINT [ck_customer_packages_cancellation]
GO
ALTER TABLE [dbo].[customer_packages]  WITH CHECK ADD  CONSTRAINT [ck_customer_packages_prices] CHECK  (([package_price_snapshot]>=(0) AND [purchased_price]>=(0)))
GO
ALTER TABLE [dbo].[customer_packages] CHECK CONSTRAINT [ck_customer_packages_prices]
GO
ALTER TABLE [dbo].[customer_packages]  WITH CHECK ADD  CONSTRAINT [ck_customer_packages_status] CHECK  (([status]='CANCELLED' OR [status]='EXPIRED' OR [status]='CONSUMED' OR [status]='ACTIVE'))
GO
ALTER TABLE [dbo].[customer_packages] CHECK CONSTRAINT [ck_customer_packages_status]
GO
ALTER TABLE [dbo].[customer_packages]  WITH CHECK ADD  CONSTRAINT [ck_customer_packages_validity] CHECK  (([validity_days_snapshot]>=(1) AND [validity_days_snapshot]<=(3650) AND [purchase_date]<=[start_date] AND [expiry_date]>=[start_date] AND (datediff(day,[start_date],[expiry_date])+(1))=[validity_days_snapshot]))
GO
ALTER TABLE [dbo].[customer_packages] CHECK CONSTRAINT [ck_customer_packages_validity]
GO
ALTER TABLE [dbo].[customers]  WITH CHECK ADD  CONSTRAINT [ck_customers_gender] CHECK  (([gender] IS NULL OR ([gender]='PREFER_NOT_TO_SAY' OR [gender]='OTHER' OR [gender]='FEMALE' OR [gender]='MALE')))
GO
ALTER TABLE [dbo].[customers] CHECK CONSTRAINT [ck_customers_gender]
GO
ALTER TABLE [dbo].[customers]  WITH CHECK ADD  CONSTRAINT [ck_customers_mobile_normalized] CHECK  ((len([mobile_normalized])>=(1) AND len([mobile_normalized])<=(30) AND NOT ([mobile_normalized]) collate Latin1_General_100_BIN2 like '%[^0-9]%'))
GO
ALTER TABLE [dbo].[customers] CHECK CONSTRAINT [ck_customers_mobile_normalized]
GO
ALTER TABLE [dbo].[customers]  WITH CHECK ADD  CONSTRAINT [ck_customers_whatsapp_normalized] CHECK  (([whats_app_normalized] IS NULL OR len([whats_app_normalized])>=(1) AND len([whats_app_normalized])<=(30) AND NOT ([whats_app_normalized]) collate Latin1_General_100_BIN2 like '%[^0-9]%'))
GO
ALTER TABLE [dbo].[customers] CHECK CONSTRAINT [ck_customers_whatsapp_normalized]
GO
ALTER TABLE [dbo].[employee_availability_rules]  WITH CHECK ADD  CONSTRAINT [ck_employee_availability_dates] CHECK  (([effective_to] IS NULL OR [effective_to]>=[effective_from]))
GO
ALTER TABLE [dbo].[employee_availability_rules] CHECK CONSTRAINT [ck_employee_availability_dates]
GO
ALTER TABLE [dbo].[employee_availability_rules]  WITH CHECK ADD  CONSTRAINT [ck_employee_availability_day] CHECK  (([day_of_week]>=(0) AND [day_of_week]<=(6)))
GO
ALTER TABLE [dbo].[employee_availability_rules] CHECK CONSTRAINT [ck_employee_availability_day]
GO
ALTER TABLE [dbo].[employee_availability_rules]  WITH CHECK ADD  CONSTRAINT [ck_employee_availability_time] CHECK  (([start_time]<[end_time]))
GO
ALTER TABLE [dbo].[employee_availability_rules] CHECK CONSTRAINT [ck_employee_availability_time]
GO
ALTER TABLE [dbo].[employee_commissions]  WITH CHECK ADD  CONSTRAINT [ck_employee_commissions_amounts] CHECK  (([basis_amount]>=(0) AND [rule_value]>=(0) AND ([contribution_percentage]>=(0) AND [contribution_percentage]<=(100)) AND [commission_amount]<>(0)))
GO
ALTER TABLE [dbo].[employee_commissions] CHECK CONSTRAINT [ck_employee_commissions_amounts]
GO
ALTER TABLE [dbo].[employee_commissions]  WITH CHECK ADD  CONSTRAINT [ck_employee_commissions_basis] CHECK  (([basis_snapshot]='NET_AFTER_TAX' OR [basis_snapshot]='NET_BEFORE_TAX' OR [basis_snapshot]='GROSS'))
GO
ALTER TABLE [dbo].[employee_commissions] CHECK CONSTRAINT [ck_employee_commissions_basis]
GO
ALTER TABLE [dbo].[employee_commissions]  WITH CHECK ADD  CONSTRAINT [ck_employee_commissions_method] CHECK  (([calculation_method_snapshot]='FIXED' OR [calculation_method_snapshot]='PERCENTAGE'))
GO
ALTER TABLE [dbo].[employee_commissions] CHECK CONSTRAINT [ck_employee_commissions_method]
GO
ALTER TABLE [dbo].[employee_commissions]  WITH CHECK ADD  CONSTRAINT [ck_employee_commissions_reversal] CHECK  (([status]='EARNED' AND [reverses_commission_id] IS NULL AND [commission_amount]>(0) OR [status]='REVERSED' AND [reverses_commission_id] IS NOT NULL AND [commission_amount]<(0)))
GO
ALTER TABLE [dbo].[employee_commissions] CHECK CONSTRAINT [ck_employee_commissions_reversal]
GO
ALTER TABLE [dbo].[employee_commissions]  WITH CHECK ADD  CONSTRAINT [ck_employee_commissions_status] CHECK  (([status]='REVERSED' OR [status]='EARNED'))
GO
ALTER TABLE [dbo].[employee_commissions] CHECK CONSTRAINT [ck_employee_commissions_status]
GO
ALTER TABLE [dbo].[employee_shifts]  WITH CHECK ADD  CONSTRAINT [ck_employee_shifts_break] CHECK  (([break_minutes]>=(0) AND [break_minutes]<=(720)))
GO
ALTER TABLE [dbo].[employee_shifts] CHECK CONSTRAINT [ck_employee_shifts_break]
GO
ALTER TABLE [dbo].[employee_shifts]  WITH CHECK ADD  CONSTRAINT [ck_employee_shifts_time] CHECK  (([start_time]<[end_time]))
GO
ALTER TABLE [dbo].[employee_shifts] CHECK CONSTRAINT [ck_employee_shifts_time]
GO
ALTER TABLE [dbo].[employee_skills]  WITH CHECK ADD  CONSTRAINT [ck_employee_skills_custom_duration] CHECK  (([custom_duration_minutes] IS NULL OR [custom_duration_minutes]>=(5) AND [custom_duration_minutes]<=(720)))
GO
ALTER TABLE [dbo].[employee_skills] CHECK CONSTRAINT [ck_employee_skills_custom_duration]
GO
ALTER TABLE [dbo].[employee_skills]  WITH CHECK ADD  CONSTRAINT [ck_employee_skills_proficiency] CHECK  (([proficiency_level]>=(1) AND [proficiency_level]<=(5)))
GO
ALTER TABLE [dbo].[employee_skills] CHECK CONSTRAINT [ck_employee_skills_proficiency]
GO
ALTER TABLE [dbo].[employee_time_off]  WITH CHECK ADD  CONSTRAINT [ck_employee_time_off_approval] CHECK  (([status]='APPROVED' AND [approved_by_user_id] IS NOT NULL AND [approved_at_utc] IS NOT NULL OR [status]<>'APPROVED'))
GO
ALTER TABLE [dbo].[employee_time_off] CHECK CONSTRAINT [ck_employee_time_off_approval]
GO
ALTER TABLE [dbo].[employee_time_off]  WITH CHECK ADD  CONSTRAINT [ck_employee_time_off_dates] CHECK  (([end_date]>=[start_date]))
GO
ALTER TABLE [dbo].[employee_time_off] CHECK CONSTRAINT [ck_employee_time_off_dates]
GO
ALTER TABLE [dbo].[employee_time_off]  WITH CHECK ADD  CONSTRAINT [ck_employee_time_off_status] CHECK  (([status]='CANCELLED' OR [status]='REJECTED' OR [status]='APPROVED' OR [status]='PENDING'))
GO
ALTER TABLE [dbo].[employee_time_off] CHECK CONSTRAINT [ck_employee_time_off_status]
GO
ALTER TABLE [dbo].[employee_time_off]  WITH CHECK ADD  CONSTRAINT [ck_employee_time_off_times] CHECK  (([start_time] IS NULL AND [end_time] IS NULL OR [start_time] IS NOT NULL AND [end_time] IS NOT NULL AND [start_time]<[end_time]))
GO
ALTER TABLE [dbo].[employee_time_off] CHECK CONSTRAINT [ck_employee_time_off_times]
GO
ALTER TABLE [dbo].[employee_time_off]  WITH CHECK ADD  CONSTRAINT [ck_employee_time_off_type] CHECK  (([type]='OTHER' OR [type]='UNPAID_LEAVE' OR [type]='SICK_LEAVE' OR [type]='ANNUAL_LEAVE'))
GO
ALTER TABLE [dbo].[employee_time_off] CHECK CONSTRAINT [ck_employee_time_off_type]
GO
ALTER TABLE [dbo].[employees]  WITH CHECK ADD  CONSTRAINT [ck_employee_profiles_target] CHECK  (([target]>=(0)))
GO
ALTER TABLE [dbo].[employees] CHECK CONSTRAINT [ck_employee_profiles_target]
GO
ALTER TABLE [dbo].[goods_receipt_lines]  WITH CHECK ADD  CONSTRAINT [ck_goods_receipt_lines_amounts] CHECK  (([unit_cost_snapshot]>=(0) AND [tax_amount]>=(0) AND [total_amount]>=(0)))
GO
ALTER TABLE [dbo].[goods_receipt_lines] CHECK CONSTRAINT [ck_goods_receipt_lines_amounts]
GO
ALTER TABLE [dbo].[goods_receipt_lines]  WITH CHECK ADD  CONSTRAINT [ck_goods_receipt_lines_display_order] CHECK  (([display_order]>=(0) AND [display_order]<=(9999)))
GO
ALTER TABLE [dbo].[goods_receipt_lines] CHECK CONSTRAINT [ck_goods_receipt_lines_display_order]
GO
ALTER TABLE [dbo].[goods_receipt_lines]  WITH CHECK ADD  CONSTRAINT [ck_goods_receipt_lines_quantities] CHECK  (([accepted_quantity]>=(0) AND [rejected_quantity]>=(0) AND ([accepted_quantity]+[rejected_quantity])>(0)))
GO
ALTER TABLE [dbo].[goods_receipt_lines] CHECK CONSTRAINT [ck_goods_receipt_lines_quantities]
GO
ALTER TABLE [dbo].[goods_receipt_lines]  WITH CHECK ADD  CONSTRAINT [ck_goods_receipt_lines_rejection_reason] CHECK  (([rejected_quantity]=(0) OR [rejection_reason] IS NOT NULL AND len(ltrim(rtrim([rejection_reason])))>(0)))
GO
ALTER TABLE [dbo].[goods_receipt_lines] CHECK CONSTRAINT [ck_goods_receipt_lines_rejection_reason]
GO
ALTER TABLE [dbo].[goods_receipt_status_history]  WITH CHECK ADD  CONSTRAINT [ck_goods_receipt_history_from_status] CHECK  (([from_status] IS NULL OR ([from_status]='VOIDED' OR [from_status]='POSTED' OR [from_status]='DRAFT')))
GO
ALTER TABLE [dbo].[goods_receipt_status_history] CHECK CONSTRAINT [ck_goods_receipt_history_from_status]
GO
ALTER TABLE [dbo].[goods_receipt_status_history]  WITH CHECK ADD  CONSTRAINT [ck_goods_receipt_history_to_status] CHECK  (([to_status]='VOIDED' OR [to_status]='POSTED' OR [to_status]='DRAFT'))
GO
ALTER TABLE [dbo].[goods_receipt_status_history] CHECK CONSTRAINT [ck_goods_receipt_history_to_status]
GO
ALTER TABLE [dbo].[goods_receipts]  WITH CHECK ADD  CONSTRAINT [ck_goods_receipts_amounts] CHECK  (([subtotal_amount]>=(0) AND [tax_amount]>=(0) AND [total_amount]>=(0)))
GO
ALTER TABLE [dbo].[goods_receipts] CHECK CONSTRAINT [ck_goods_receipts_amounts]
GO
ALTER TABLE [dbo].[goods_receipts]  WITH CHECK ADD  CONSTRAINT [ck_goods_receipts_currency_digits] CHECK  (([currency_decimal_digits_snapshot]>=(0) AND [currency_decimal_digits_snapshot]<=(4)))
GO
ALTER TABLE [dbo].[goods_receipts] CHECK CONSTRAINT [ck_goods_receipts_currency_digits]
GO
ALTER TABLE [dbo].[goods_receipts]  WITH CHECK ADD  CONSTRAINT [ck_goods_receipts_draft_fields] CHECK  (([status]<>'DRAFT' OR [receipt_number] IS NULL AND [posted_at_utc] IS NULL AND [posted_stock_transaction_id] IS NULL AND [voided_at_utc] IS NULL AND [reversal_stock_transaction_id] IS NULL))
GO
ALTER TABLE [dbo].[goods_receipts] CHECK CONSTRAINT [ck_goods_receipts_draft_fields]
GO
ALTER TABLE [dbo].[goods_receipts]  WITH CHECK ADD  CONSTRAINT [ck_goods_receipts_posted_fields] CHECK  (([status]='DRAFT' OR [receipt_number] IS NOT NULL AND len(ltrim(rtrim([receipt_number])))>(0) AND [posted_at_utc] IS NOT NULL AND [posted_stock_transaction_id] IS NOT NULL))
GO
ALTER TABLE [dbo].[goods_receipts] CHECK CONSTRAINT [ck_goods_receipts_posted_fields]
GO
ALTER TABLE [dbo].[goods_receipts]  WITH CHECK ADD  CONSTRAINT [ck_goods_receipts_status] CHECK  (([status]='VOIDED' OR [status]='POSTED' OR [status]='DRAFT'))
GO
ALTER TABLE [dbo].[goods_receipts] CHECK CONSTRAINT [ck_goods_receipts_status]
GO
ALTER TABLE [dbo].[goods_receipts]  WITH CHECK ADD  CONSTRAINT [ck_goods_receipts_void_fields] CHECK  (([status]<>'VOIDED' OR [voided_at_utc] IS NOT NULL AND [void_reason] IS NOT NULL AND len(ltrim(rtrim([void_reason])))>(0) AND [reversal_stock_transaction_id] IS NOT NULL))
GO
ALTER TABLE [dbo].[goods_receipts] CHECK CONSTRAINT [ck_goods_receipts_void_fields]
GO
ALTER TABLE [dbo].[inventory_transfer_lines]  WITH CHECK ADD  CONSTRAINT [ck_inventory_transfer_lines_cost] CHECK  (([unit_cost_snapshot]>=(0)))
GO
ALTER TABLE [dbo].[inventory_transfer_lines] CHECK CONSTRAINT [ck_inventory_transfer_lines_cost]
GO
ALTER TABLE [dbo].[inventory_transfer_lines]  WITH CHECK ADD  CONSTRAINT [ck_inventory_transfer_lines_display_order] CHECK  (([display_order]>=(0) AND [display_order]<=(9999)))
GO
ALTER TABLE [dbo].[inventory_transfer_lines] CHECK CONSTRAINT [ck_inventory_transfer_lines_display_order]
GO
ALTER TABLE [dbo].[inventory_transfer_lines]  WITH CHECK ADD  CONSTRAINT [ck_inventory_transfer_lines_quantities] CHECK  (([requested_quantity]>(0) AND [shipped_quantity]>=(0) AND [received_quantity]>=(0) AND [shipped_quantity]<=[requested_quantity] AND [received_quantity]<=[shipped_quantity]))
GO
ALTER TABLE [dbo].[inventory_transfer_lines] CHECK CONSTRAINT [ck_inventory_transfer_lines_quantities]
GO
ALTER TABLE [dbo].[inventory_transfer_status_history]  WITH CHECK ADD  CONSTRAINT [ck_inventory_transfer_history_from_status] CHECK  (([from_status] IS NULL OR ([from_status]='CANCELLED' OR [from_status]='RECEIVED' OR [from_status]='IN_TRANSIT' OR [from_status]='APPROVED' OR [from_status]='DRAFT')))
GO
ALTER TABLE [dbo].[inventory_transfer_status_history] CHECK CONSTRAINT [ck_inventory_transfer_history_from_status]
GO
ALTER TABLE [dbo].[inventory_transfer_status_history]  WITH CHECK ADD  CONSTRAINT [ck_inventory_transfer_history_to_status] CHECK  (([to_status]='CANCELLED' OR [to_status]='RECEIVED' OR [to_status]='IN_TRANSIT' OR [to_status]='APPROVED' OR [to_status]='DRAFT'))
GO
ALTER TABLE [dbo].[inventory_transfer_status_history] CHECK CONSTRAINT [ck_inventory_transfer_history_to_status]
GO
ALTER TABLE [dbo].[inventory_transfers]  WITH CHECK ADD  CONSTRAINT [ck_inventory_transfers_approved] CHECK  ((NOT ([status]='RECEIVED' OR [status]='IN_TRANSIT' OR [status]='APPROVED') OR [approved_at_utc] IS NOT NULL))
GO
ALTER TABLE [dbo].[inventory_transfers] CHECK CONSTRAINT [ck_inventory_transfers_approved]
GO
ALTER TABLE [dbo].[inventory_transfers]  WITH CHECK ADD  CONSTRAINT [ck_inventory_transfers_branches] CHECK  (([source_branch_id]<>[destination_branch_id]))
GO
ALTER TABLE [dbo].[inventory_transfers] CHECK CONSTRAINT [ck_inventory_transfers_branches]
GO
ALTER TABLE [dbo].[inventory_transfers]  WITH CHECK ADD  CONSTRAINT [ck_inventory_transfers_cancelled] CHECK  (([status]<>'CANCELLED' OR [cancelled_at_utc] IS NOT NULL AND [cancellation_reason] IS NOT NULL AND len(ltrim(rtrim([cancellation_reason])))>(0)))
GO
ALTER TABLE [dbo].[inventory_transfers] CHECK CONSTRAINT [ck_inventory_transfers_cancelled]
GO
ALTER TABLE [dbo].[inventory_transfers]  WITH CHECK ADD  CONSTRAINT [ck_inventory_transfers_draft_fields] CHECK  (([status]<>'DRAFT' OR [transfer_number] IS NULL AND [approved_at_utc] IS NULL AND [shipped_at_utc] IS NULL AND [received_at_utc] IS NULL AND [cancelled_at_utc] IS NULL AND [outbound_stock_transaction_id] IS NULL AND [inbound_stock_transaction_id] IS NULL))
GO
ALTER TABLE [dbo].[inventory_transfers] CHECK CONSTRAINT [ck_inventory_transfers_draft_fields]
GO
ALTER TABLE [dbo].[inventory_transfers]  WITH CHECK ADD  CONSTRAINT [ck_inventory_transfers_number] CHECK  (([status]='CANCELLED' OR [status]='DRAFT' OR [transfer_number] IS NOT NULL AND len(ltrim(rtrim([transfer_number])))>(0)))
GO
ALTER TABLE [dbo].[inventory_transfers] CHECK CONSTRAINT [ck_inventory_transfers_number]
GO
ALTER TABLE [dbo].[inventory_transfers]  WITH CHECK ADD  CONSTRAINT [ck_inventory_transfers_received] CHECK  (([status]<>'RECEIVED' OR [received_at_utc] IS NOT NULL AND [inbound_stock_transaction_id] IS NOT NULL))
GO
ALTER TABLE [dbo].[inventory_transfers] CHECK CONSTRAINT [ck_inventory_transfers_received]
GO
ALTER TABLE [dbo].[inventory_transfers]  WITH CHECK ADD  CONSTRAINT [ck_inventory_transfers_shipped] CHECK  ((NOT ([status]='RECEIVED' OR [status]='IN_TRANSIT') OR [shipped_at_utc] IS NOT NULL AND [outbound_stock_transaction_id] IS NOT NULL))
GO
ALTER TABLE [dbo].[inventory_transfers] CHECK CONSTRAINT [ck_inventory_transfers_shipped]
GO
ALTER TABLE [dbo].[inventory_transfers]  WITH CHECK ADD  CONSTRAINT [ck_inventory_transfers_status] CHECK  (([status]='CANCELLED' OR [status]='RECEIVED' OR [status]='IN_TRANSIT' OR [status]='APPROVED' OR [status]='DRAFT'))
GO
ALTER TABLE [dbo].[inventory_transfers] CHECK CONSTRAINT [ck_inventory_transfers_status]
GO
ALTER TABLE [dbo].[invoice_adjustment_allocations]  WITH CHECK ADD  CONSTRAINT [ck_invoice_adjustment_allocations_amount] CHECK  (([allocated_amount]>=(0)))
GO
ALTER TABLE [dbo].[invoice_adjustment_allocations] CHECK CONSTRAINT [ck_invoice_adjustment_allocations_amount]
GO
ALTER TABLE [dbo].[invoice_adjustment_allocations]  WITH CHECK ADD  CONSTRAINT [ck_invoice_adjustment_allocations_display_order] CHECK  (([display_order]>=(0) AND [display_order]<=(9999)))
GO
ALTER TABLE [dbo].[invoice_adjustment_allocations] CHECK CONSTRAINT [ck_invoice_adjustment_allocations_display_order]
GO
ALTER TABLE [dbo].[invoice_adjustments]  WITH CHECK ADD  CONSTRAINT [ck_invoice_adjustments_display_order] CHECK  (([display_order]>=(0) AND [display_order]<=(9999)))
GO
ALTER TABLE [dbo].[invoice_adjustments] CHECK CONSTRAINT [ck_invoice_adjustments_display_order]
GO
ALTER TABLE [dbo].[invoice_adjustments]  WITH CHECK ADD  CONSTRAINT [ck_invoice_adjustments_method] CHECK  (([calculation_method]='PERCENTAGE' OR [calculation_method]='AMOUNT'))
GO
ALTER TABLE [dbo].[invoice_adjustments] CHECK CONSTRAINT [ck_invoice_adjustments_method]
GO
ALTER TABLE [dbo].[invoice_adjustments]  WITH CHECK ADD  CONSTRAINT [ck_invoice_adjustments_scope] CHECK  (([scope]='LINE' AND [invoice_line_id] IS NOT NULL OR [scope]='INVOICE' AND [invoice_line_id] IS NULL))
GO
ALTER TABLE [dbo].[invoice_adjustments] CHECK CONSTRAINT [ck_invoice_adjustments_scope]
GO
ALTER TABLE [dbo].[invoice_adjustments]  WITH CHECK ADD  CONSTRAINT [ck_invoice_adjustments_source] CHECK  (([adjustment_type]='MANUAL_DISCOUNT' AND [source_membership_subscription_id] IS NULL AND [source_loyalty_transaction_id] IS NULL AND [source_customer_package_id] IS NULL OR [adjustment_type]='MEMBERSHIP_DISCOUNT' AND [source_membership_subscription_id] IS NOT NULL AND [source_loyalty_transaction_id] IS NULL AND [source_customer_package_id] IS NULL OR [adjustment_type]='LOYALTY_REDEMPTION' AND [source_membership_subscription_id] IS NULL AND [source_loyalty_transaction_id] IS NOT NULL AND [source_customer_package_id] IS NULL AND [loyalty_points_snapshot] IS NOT NULL AND [loyalty_points_snapshot]>(0) AND [loyalty_conversion_rate_snapshot] IS NOT NULL AND [loyalty_conversion_rate_snapshot]>(0) OR [adjustment_type]='PACKAGE_CREDIT' AND [source_membership_subscription_id] IS NULL AND [source_loyalty_transaction_id] IS NULL AND [source_customer_package_id] IS NOT NULL AND [package_covered_quantity_snapshot] IS NOT NULL AND [package_covered_quantity_snapshot]>(0)))
GO
ALTER TABLE [dbo].[invoice_adjustments] CHECK CONSTRAINT [ck_invoice_adjustments_source]
GO
ALTER TABLE [dbo].[invoice_adjustments]  WITH CHECK ADD  CONSTRAINT [ck_invoice_adjustments_type] CHECK  (([adjustment_type]='PACKAGE_CREDIT' OR [adjustment_type]='LOYALTY_REDEMPTION' OR [adjustment_type]='MEMBERSHIP_DISCOUNT' OR [adjustment_type]='MANUAL_DISCOUNT'))
GO
ALTER TABLE [dbo].[invoice_adjustments] CHECK CONSTRAINT [ck_invoice_adjustments_type]
GO
ALTER TABLE [dbo].[invoice_adjustments]  WITH CHECK ADD  CONSTRAINT [ck_invoice_adjustments_values] CHECK  (([requested_value]>=(0) AND [calculated_amount]>=(0) AND ([calculation_method]<>'PERCENTAGE' OR [requested_value]<=(100))))
GO
ALTER TABLE [dbo].[invoice_adjustments] CHECK CONSTRAINT [ck_invoice_adjustments_values]
GO
ALTER TABLE [dbo].[invoice_line_employees]  WITH CHECK ADD  CONSTRAINT [ck_invoice_line_employees_contribution_method] CHECK  (([contribution_method]='INDIVIDUAL' OR [contribution_method]='ROLE_BASED' OR [contribution_method]='PERCENTAGE'))
GO
ALTER TABLE [dbo].[invoice_line_employees] CHECK CONSTRAINT [ck_invoice_line_employees_contribution_method]
GO
ALTER TABLE [dbo].[invoice_line_employees]  WITH CHECK ADD  CONSTRAINT [ck_invoice_line_employees_contribution_value] CHECK  (([contribution_method]='PERCENTAGE' AND ([contribution_value]>=(0) AND [contribution_value]<=(100)) OR [contribution_method]<>'PERCENTAGE' AND ([contribution_value] IS NULL OR [contribution_value]>=(0) AND [contribution_value]<=(100))))
GO
ALTER TABLE [dbo].[invoice_line_employees] CHECK CONSTRAINT [ck_invoice_line_employees_contribution_value]
GO
ALTER TABLE [dbo].[invoice_line_tax_components]  WITH CHECK ADD  CONSTRAINT [ck_invoice_line_tax_components_amounts] CHECK  (([taxable_amount]>=(0) AND [tax_amount]>=(0)))
GO
ALTER TABLE [dbo].[invoice_line_tax_components] CHECK CONSTRAINT [ck_invoice_line_tax_components_amounts]
GO
ALTER TABLE [dbo].[invoice_line_tax_components]  WITH CHECK ADD  CONSTRAINT [ck_invoice_line_tax_components_order] CHECK  (([calculation_order]>=(0) AND [calculation_order]<=(9999) AND ([display_order]>=(0) AND [display_order]<=(9999))))
GO
ALTER TABLE [dbo].[invoice_line_tax_components] CHECK CONSTRAINT [ck_invoice_line_tax_components_order]
GO
ALTER TABLE [dbo].[invoice_line_tax_components]  WITH CHECK ADD  CONSTRAINT [ck_invoice_line_tax_components_rate] CHECK  (([tax_rate_percentage]>=(0) AND [tax_rate_percentage]<=(100)))
GO
ALTER TABLE [dbo].[invoice_line_tax_components] CHECK CONSTRAINT [ck_invoice_line_tax_components_rate]
GO
ALTER TABLE [dbo].[invoice_line_tax_components]  WITH CHECK ADD  CONSTRAINT [ck_invoice_line_tax_components_source] CHECK  (([source_tax_scheme_id] IS NULL AND [source_tax_component_id] IS NULL OR [source_tax_scheme_id] IS NOT NULL AND [source_tax_component_id] IS NOT NULL))
GO
ALTER TABLE [dbo].[invoice_line_tax_components] CHECK CONSTRAINT [ck_invoice_line_tax_components_source]
GO
ALTER TABLE [dbo].[invoice_lines]  WITH CHECK ADD  CONSTRAINT [ck_invoice_lines_appointment_service] CHECK  (([appointment_service_id] IS NULL OR [line_type]='SERVICE'))
GO
ALTER TABLE [dbo].[invoice_lines] CHECK CONSTRAINT [ck_invoice_lines_appointment_service]
GO
ALTER TABLE [dbo].[invoice_lines]  WITH CHECK ADD  CONSTRAINT [ck_invoice_lines_catalog_reference] CHECK  (([line_type]='SERVICE' AND [service_id] IS NOT NULL AND [product_id] IS NULL AND [membership_plan_id] IS NULL AND [service_package_id] IS NULL OR [line_type]='PRODUCT' AND [service_id] IS NULL AND [product_id] IS NOT NULL AND [membership_plan_id] IS NULL AND [service_package_id] IS NULL OR [line_type]='MEMBERSHIP' AND [service_id] IS NULL AND [product_id] IS NULL AND [membership_plan_id] IS NOT NULL AND [service_package_id] IS NULL OR [line_type]='PACKAGE' AND [service_id] IS NULL AND [product_id] IS NULL AND [membership_plan_id] IS NULL AND [service_package_id] IS NOT NULL))
GO
ALTER TABLE [dbo].[invoice_lines] CHECK CONSTRAINT [ck_invoice_lines_catalog_reference]
GO
ALTER TABLE [dbo].[invoice_lines]  WITH CHECK ADD  CONSTRAINT [ck_invoice_lines_cost_snapshots] CHECK  (([line_type]='PRODUCT' AND [product_unit_cost_snapshot] IS NOT NULL AND [product_total_cost_snapshot] IS NOT NULL AND [product_unit_cost_snapshot]>=(0) AND [product_total_cost_snapshot]=[quantity]*[product_unit_cost_snapshot] OR [line_type]<>'PRODUCT' AND [product_unit_cost_snapshot] IS NULL AND [product_total_cost_snapshot] IS NULL))
GO
ALTER TABLE [dbo].[invoice_lines] CHECK CONSTRAINT [ck_invoice_lines_cost_snapshots]
GO
ALTER TABLE [dbo].[invoice_lines]  WITH CHECK ADD  CONSTRAINT [ck_invoice_lines_display_order] CHECK  (([display_order]>=(0) AND [display_order]<=(9999)))
GO
ALTER TABLE [dbo].[invoice_lines] CHECK CONSTRAINT [ck_invoice_lines_display_order]
GO
ALTER TABLE [dbo].[invoice_lines]  WITH CHECK ADD  CONSTRAINT [ck_invoice_lines_formulas] CHECK  (([gross_amount]=[quantity]*[charged_unit_price_snapshot] AND [discounted_amount]=(([gross_amount]-[line_adjustment_amount])-[allocated_invoice_adjustment_amount]) AND ([prices_include_tax_snapshot]=(1) AND [line_total_amount]=[discounted_amount] AND [taxable_base_amount]=([discounted_amount]-[tax_amount]) OR [prices_include_tax_snapshot]=(0) AND [taxable_base_amount]=[discounted_amount] AND [line_total_amount]=([discounted_amount]+[tax_amount]))))
GO
ALTER TABLE [dbo].[invoice_lines] CHECK CONSTRAINT [ck_invoice_lines_formulas]
GO
ALTER TABLE [dbo].[invoice_lines]  WITH CHECK ADD  CONSTRAINT [ck_invoice_lines_money] CHECK  (([catalog_unit_price_snapshot]>=(0) AND [charged_unit_price_snapshot]>=(0) AND [gross_amount]>=(0) AND [line_adjustment_amount]>=(0) AND [allocated_invoice_adjustment_amount]>=(0) AND [discounted_amount]>=(0) AND [taxable_base_amount]>=(0) AND [tax_amount]>=(0) AND [line_total_amount]>=(0)))
GO
ALTER TABLE [dbo].[invoice_lines] CHECK CONSTRAINT [ck_invoice_lines_money]
GO
ALTER TABLE [dbo].[invoice_lines]  WITH CHECK ADD  CONSTRAINT [ck_invoice_lines_price_override_reason] CHECK  (([catalog_unit_price_snapshot]=[charged_unit_price_snapshot] OR [price_override_reason] IS NOT NULL AND len(ltrim(rtrim([price_override_reason])))>(0)))
GO
ALTER TABLE [dbo].[invoice_lines] CHECK CONSTRAINT [ck_invoice_lines_price_override_reason]
GO
ALTER TABLE [dbo].[invoice_lines]  WITH CHECK ADD  CONSTRAINT [ck_invoice_lines_quantity] CHECK  (([quantity]>(0) AND (NOT ([line_type]='PACKAGE' OR [line_type]='MEMBERSHIP') OR [quantity]=(1))))
GO
ALTER TABLE [dbo].[invoice_lines] CHECK CONSTRAINT [ck_invoice_lines_quantity]
GO
ALTER TABLE [dbo].[invoice_lines]  WITH CHECK ADD  CONSTRAINT [ck_invoice_lines_type] CHECK  (([line_type]='PACKAGE' OR [line_type]='MEMBERSHIP' OR [line_type]='PRODUCT' OR [line_type]='SERVICE'))
GO
ALTER TABLE [dbo].[invoice_lines] CHECK CONSTRAINT [ck_invoice_lines_type]
GO
ALTER TABLE [dbo].[invoice_lines_temp]  WITH CHECK ADD  CONSTRAINT [ck_invoice_lines_temp_display_order] CHECK  (([display_order]>=(0)))
GO
ALTER TABLE [dbo].[invoice_lines_temp] CHECK CONSTRAINT [ck_invoice_lines_temp_display_order]
GO
ALTER TABLE [dbo].[invoice_lines_temp]  WITH CHECK ADD  CONSTRAINT [ck_invoice_lines_temp_pos_no] CHECK  (([pos_no]>(0)))
GO
ALTER TABLE [dbo].[invoice_lines_temp] CHECK CONSTRAINT [ck_invoice_lines_temp_pos_no]
GO
ALTER TABLE [dbo].[invoice_payment_status_history]  WITH CHECK ADD  CONSTRAINT [ck_invoice_payment_status_history_from_status] CHECK  (([from_status] IS NULL OR ([from_status]='CANCELLED' OR [from_status]='FAILED' OR [from_status]='SUCCEEDED' OR [from_status]='PENDING')))
GO
ALTER TABLE [dbo].[invoice_payment_status_history] CHECK CONSTRAINT [ck_invoice_payment_status_history_from_status]
GO
ALTER TABLE [dbo].[invoice_payment_status_history]  WITH CHECK ADD  CONSTRAINT [ck_invoice_payment_status_history_to_status] CHECK  (([to_status]='CANCELLED' OR [to_status]='FAILED' OR [to_status]='SUCCEEDED' OR [to_status]='PENDING'))
GO
ALTER TABLE [dbo].[invoice_payment_status_history] CHECK CONSTRAINT [ck_invoice_payment_status_history_to_status]
GO
ALTER TABLE [dbo].[invoice_payments]  WITH CHECK ADD  CONSTRAINT [ck_invoice_payments_amount] CHECK  (([amount]>(0)))
GO
ALTER TABLE [dbo].[invoice_payments] CHECK CONSTRAINT [ck_invoice_payments_amount]
GO
ALTER TABLE [dbo].[invoice_payments]  WITH CHECK ADD  CONSTRAINT [ck_invoice_payments_cash] CHECK  (([direction]='PAYMENT' AND [status]='SUCCEEDED' AND [method_code_snapshot]='CASH' AND [cash_tendered_amount] IS NOT NULL AND [cash_change_returned_amount] IS NOT NULL AND [cash_tendered_amount]>=[amount] AND [cash_change_returned_amount]=([cash_tendered_amount]-[amount]) OR NOT ([direction]='PAYMENT' AND [status]='SUCCEEDED' AND [method_code_snapshot]='CASH') AND [cash_tendered_amount] IS NULL AND [cash_change_returned_amount] IS NULL))
GO
ALTER TABLE [dbo].[invoice_payments] CHECK CONSTRAINT [ck_invoice_payments_cash]
GO
ALTER TABLE [dbo].[invoice_payments]  WITH CHECK ADD  CONSTRAINT [ck_invoice_payments_cash_status] CHECK  (([method_code_snapshot]<>'CASH' OR [status]='SUCCEEDED'))
GO
ALTER TABLE [dbo].[invoice_payments] CHECK CONSTRAINT [ck_invoice_payments_cash_status]
GO
ALTER TABLE [dbo].[invoice_payments]  WITH CHECK ADD  CONSTRAINT [ck_invoice_payments_currency_digits] CHECK  (([currency_decimal_digits_snapshot]>=(0) AND [currency_decimal_digits_snapshot]<=(4)))
GO
ALTER TABLE [dbo].[invoice_payments] CHECK CONSTRAINT [ck_invoice_payments_currency_digits]
GO
ALTER TABLE [dbo].[invoice_payments]  WITH CHECK ADD  CONSTRAINT [ck_invoice_payments_direction] CHECK  (([direction]='REFUND' OR [direction]='PAYMENT'))
GO
ALTER TABLE [dbo].[invoice_payments] CHECK CONSTRAINT [ck_invoice_payments_direction]
GO
ALTER TABLE [dbo].[invoice_payments]  WITH CHECK ADD  CONSTRAINT [ck_invoice_payments_method_code] CHECK  (([method_code_snapshot]='WALLET' OR [method_code_snapshot]='NET_BANKING' OR [method_code_snapshot]='APPLE_PAY' OR [method_code_snapshot]='MASTERCARD' OR [method_code_snapshot]='VISA' OR [method_code_snapshot]='KNET' OR [method_code_snapshot]='WAMD' OR [method_code_snapshot]='UPI' OR [method_code_snapshot]='CARD' OR [method_code_snapshot]='CASH'))
GO
ALTER TABLE [dbo].[invoice_payments] CHECK CONSTRAINT [ck_invoice_payments_method_code]
GO
ALTER TABLE [dbo].[invoice_payments]  WITH CHECK ADD  CONSTRAINT [ck_invoice_payments_relationship] CHECK  (([direction]='PAYMENT' AND [parent_payment_id] IS NULL AND [sales_return_id] IS NULL OR [direction]='REFUND' AND [parent_payment_id] IS NOT NULL))
GO
ALTER TABLE [dbo].[invoice_payments] CHECK CONSTRAINT [ck_invoice_payments_relationship]
GO
ALTER TABLE [dbo].[invoice_payments]  WITH CHECK ADD  CONSTRAINT [ck_invoice_payments_status] CHECK  (([status]='CANCELLED' OR [status]='FAILED' OR [status]='SUCCEEDED' OR [status]='PENDING'))
GO
ALTER TABLE [dbo].[invoice_payments] CHECK CONSTRAINT [ck_invoice_payments_status]
GO
ALTER TABLE [dbo].[invoice_payments]  WITH CHECK ADD  CONSTRAINT [ck_invoice_payments_status_timestamps] CHECK  (([status]='PENDING' AND [succeeded_at_utc] IS NULL AND [failed_at_utc] IS NULL AND [cancelled_at_utc] IS NULL OR [status]='SUCCEEDED' AND [succeeded_at_utc] IS NOT NULL AND [failed_at_utc] IS NULL AND [cancelled_at_utc] IS NULL OR [status]='FAILED' AND [succeeded_at_utc] IS NULL AND [failed_at_utc] IS NOT NULL AND [cancelled_at_utc] IS NULL OR [status]='CANCELLED' AND [succeeded_at_utc] IS NULL AND [failed_at_utc] IS NULL AND [cancelled_at_utc] IS NOT NULL))
GO
ALTER TABLE [dbo].[invoice_payments] CHECK CONSTRAINT [ck_invoice_payments_status_timestamps]
GO
ALTER TABLE [dbo].[invoice_status_history]  WITH CHECK ADD  CONSTRAINT [ck_invoice_status_history_commercial_status] CHECK  ((([from_commercial_status] IS NULL OR ([from_commercial_status]='VOIDED' OR [from_commercial_status]='POSTED' OR [from_commercial_status]='DRAFT')) AND ([to_commercial_status] IS NULL OR ([to_commercial_status]='VOIDED' OR [to_commercial_status]='POSTED' OR [to_commercial_status]='DRAFT'))))
GO
ALTER TABLE [dbo].[invoice_status_history] CHECK CONSTRAINT [ck_invoice_status_history_commercial_status]
GO
ALTER TABLE [dbo].[invoice_status_history]  WITH CHECK ADD  CONSTRAINT [ck_invoice_status_history_dimension] CHECK  (([event_type]='COMMERCIAL' AND [to_commercial_status] IS NOT NULL AND [from_settlement_status] IS NULL AND [to_settlement_status] IS NULL OR [event_type]='SETTLEMENT' AND [to_settlement_status] IS NOT NULL AND [from_commercial_status] IS NULL AND [to_commercial_status] IS NULL))
GO
ALTER TABLE [dbo].[invoice_status_history] CHECK CONSTRAINT [ck_invoice_status_history_dimension]
GO
ALTER TABLE [dbo].[invoice_status_history]  WITH CHECK ADD  CONSTRAINT [ck_invoice_status_history_event_type] CHECK  (([event_type]='SETTLEMENT' OR [event_type]='COMMERCIAL'))
GO
ALTER TABLE [dbo].[invoice_status_history] CHECK CONSTRAINT [ck_invoice_status_history_event_type]
GO
ALTER TABLE [dbo].[invoice_status_history]  WITH CHECK ADD  CONSTRAINT [ck_invoice_status_history_settlement_status] CHECK  ((([from_settlement_status] IS NULL OR ([from_settlement_status]='REFUNDED' OR [from_settlement_status]='PARTIALLY_REFUNDED' OR [from_settlement_status]='PAID' OR [from_settlement_status]='UNPAID')) AND ([to_settlement_status] IS NULL OR ([to_settlement_status]='REFUNDED' OR [to_settlement_status]='PARTIALLY_REFUNDED' OR [to_settlement_status]='PAID' OR [to_settlement_status]='UNPAID'))))
GO
ALTER TABLE [dbo].[invoice_status_history] CHECK CONSTRAINT [ck_invoice_status_history_settlement_status]
GO
ALTER TABLE [dbo].[loyalty_accounts]  WITH CHECK ADD  CONSTRAINT [ck_loyalty_accounts_current_points] CHECK  (([current_points]>=(0)))
GO
ALTER TABLE [dbo].[loyalty_accounts] CHECK CONSTRAINT [ck_loyalty_accounts_current_points]
GO
ALTER TABLE [dbo].[loyalty_transactions]  WITH CHECK ADD  CONSTRAINT [ck_loyalty_transactions_balance] CHECK  (([balance_before]>=(0) AND [balance_after]>=(0) AND [balance_after]=([balance_before]+[points_delta])))
GO
ALTER TABLE [dbo].[loyalty_transactions] CHECK CONSTRAINT [ck_loyalty_transactions_balance]
GO
ALTER TABLE [dbo].[loyalty_transactions]  WITH CHECK ADD  CONSTRAINT [ck_loyalty_transactions_points_range] CHECK  (([points_delta]>=(-1000000000) AND [points_delta]<=(1000000000) AND [points_delta]<>(0)))
GO
ALTER TABLE [dbo].[loyalty_transactions] CHECK CONSTRAINT [ck_loyalty_transactions_points_range]
GO
ALTER TABLE [dbo].[loyalty_transactions]  WITH CHECK ADD  CONSTRAINT [ck_loyalty_transactions_reversal] CHECK  (([transaction_type]='REVERSAL' AND [reverses_transaction_id] IS NOT NULL OR [transaction_type]<>'REVERSAL' AND [reverses_transaction_id] IS NULL))
GO
ALTER TABLE [dbo].[loyalty_transactions] CHECK CONSTRAINT [ck_loyalty_transactions_reversal]
GO
ALTER TABLE [dbo].[loyalty_transactions]  WITH CHECK ADD  CONSTRAINT [ck_loyalty_transactions_source] CHECK  (([source_type]='MIGRATION' OR [source_type]='SYSTEM' OR [source_type]='POS' OR [source_type]='MANUAL'))
GO
ALTER TABLE [dbo].[loyalty_transactions] CHECK CONSTRAINT [ck_loyalty_transactions_source]
GO
ALTER TABLE [dbo].[loyalty_transactions]  WITH CHECK ADD  CONSTRAINT [ck_loyalty_transactions_type_delta] CHECK  (([transaction_type]='EARN' AND [points_delta]>(0) OR ([transaction_type]='EXPIRE' OR [transaction_type]='REDEEM') AND [points_delta]<(0) OR ([transaction_type]='REVERSAL' OR [transaction_type]='ADJUSTMENT') AND [points_delta]<>(0)))
GO
ALTER TABLE [dbo].[loyalty_transactions] CHECK CONSTRAINT [ck_loyalty_transactions_type_delta]
GO
ALTER TABLE [dbo].[loyalty_transactions]  WITH CHECK ADD  CONSTRAINT [ck_loyalty_transactions_typed_reference] CHECK  ((([invoice_line_id] IS NULL OR [invoice_id] IS NOT NULL) AND ([sales_return_id] IS NULL OR [invoice_id] IS NOT NULL AND [source_type]='POS' AND [transaction_type]='REVERSAL' AND [reverses_transaction_id] IS NOT NULL)))
GO
ALTER TABLE [dbo].[loyalty_transactions] CHECK CONSTRAINT [ck_loyalty_transactions_typed_reference]
GO
ALTER TABLE [dbo].[loyalty_transactions]  WITH CHECK ADD  CONSTRAINT [ck_loyalty_transactions_typed_source] CHECK  (([source_type]<>'POS' OR [invoice_id] IS NOT NULL OR [sales_return_id] IS NOT NULL))
GO
ALTER TABLE [dbo].[loyalty_transactions] CHECK CONSTRAINT [ck_loyalty_transactions_typed_source]
GO
ALTER TABLE [dbo].[membership_plans]  WITH CHECK ADD  CONSTRAINT [ck_membership_plans_discount] CHECK  (([discount_percentage]>=(0) AND [discount_percentage]<=(100)))
GO
ALTER TABLE [dbo].[membership_plans] CHECK CONSTRAINT [ck_membership_plans_discount]
GO
ALTER TABLE [dbo].[membership_plans]  WITH CHECK ADD  CONSTRAINT [ck_membership_plans_display_order] CHECK  (([display_order]>=(0) AND [display_order]<=(9999)))
GO
ALTER TABLE [dbo].[membership_plans] CHECK CONSTRAINT [ck_membership_plans_display_order]
GO
ALTER TABLE [dbo].[membership_plans]  WITH CHECK ADD  CONSTRAINT [ck_membership_plans_price] CHECK  (([price]>=(0)))
GO
ALTER TABLE [dbo].[membership_plans] CHECK CONSTRAINT [ck_membership_plans_price]
GO
ALTER TABLE [dbo].[membership_plans]  WITH CHECK ADD  CONSTRAINT [ck_membership_plans_validity_days] CHECK  (([validity_days]>=(1) AND [validity_days]<=(3650)))
GO
ALTER TABLE [dbo].[membership_plans] CHECK CONSTRAINT [ck_membership_plans_validity_days]
GO
ALTER TABLE [dbo].[membership_subscriptions]  WITH CHECK ADD  CONSTRAINT [ck_membership_subscriptions_cancellation] CHECK  (([cancelled_at_utc] IS NULL AND [cancellation_reason] IS NULL OR [cancelled_at_utc] IS NOT NULL AND [cancellation_reason] IS NOT NULL))
GO
ALTER TABLE [dbo].[membership_subscriptions] CHECK CONSTRAINT [ck_membership_subscriptions_cancellation]
GO
ALTER TABLE [dbo].[membership_subscriptions]  WITH CHECK ADD  CONSTRAINT [ck_membership_subscriptions_dates] CHECK  (([purchase_date]<=[start_date] AND [expiry_date]>=[start_date] AND (datediff(day,[start_date],[expiry_date])+(1))=[validity_days_snapshot]))
GO
ALTER TABLE [dbo].[membership_subscriptions] CHECK CONSTRAINT [ck_membership_subscriptions_dates]
GO
ALTER TABLE [dbo].[membership_subscriptions]  WITH CHECK ADD  CONSTRAINT [ck_membership_subscriptions_discount] CHECK  (([discount_percentage_snapshot]>=(0) AND [discount_percentage_snapshot]<=(100)))
GO
ALTER TABLE [dbo].[membership_subscriptions] CHECK CONSTRAINT [ck_membership_subscriptions_discount]
GO
ALTER TABLE [dbo].[membership_subscriptions]  WITH CHECK ADD  CONSTRAINT [ck_membership_subscriptions_paid_amount] CHECK  (([paid_amount]=[purchased_price]))
GO
ALTER TABLE [dbo].[membership_subscriptions] CHECK CONSTRAINT [ck_membership_subscriptions_paid_amount]
GO
ALTER TABLE [dbo].[membership_subscriptions]  WITH CHECK ADD  CONSTRAINT [ck_membership_subscriptions_plan_price] CHECK  (([plan_price_snapshot]>=(0)))
GO
ALTER TABLE [dbo].[membership_subscriptions] CHECK CONSTRAINT [ck_membership_subscriptions_plan_price]
GO
ALTER TABLE [dbo].[membership_subscriptions]  WITH CHECK ADD  CONSTRAINT [ck_membership_subscriptions_purchase_source] CHECK  (([purchase_invoice_id] IS NULL AND [purchase_invoice_line_id] IS NULL AND [purchase_invoice_line_type] IS NULL OR [purchase_invoice_id] IS NOT NULL AND [purchase_invoice_line_id] IS NOT NULL AND [purchase_invoice_line_type] IS NOT NULL AND [purchase_invoice_line_type]='MEMBERSHIP'))
GO
ALTER TABLE [dbo].[membership_subscriptions] CHECK CONSTRAINT [ck_membership_subscriptions_purchase_source]
GO
ALTER TABLE [dbo].[membership_subscriptions]  WITH CHECK ADD  CONSTRAINT [ck_membership_subscriptions_purchased_price] CHECK  (([purchased_price]>=(0)))
GO
ALTER TABLE [dbo].[membership_subscriptions] CHECK CONSTRAINT [ck_membership_subscriptions_purchased_price]
GO
ALTER TABLE [dbo].[membership_subscriptions]  WITH CHECK ADD  CONSTRAINT [ck_membership_subscriptions_validity_days] CHECK  (([validity_days_snapshot]>=(1) AND [validity_days_snapshot]<=(3650)))
GO
ALTER TABLE [dbo].[membership_subscriptions] CHECK CONSTRAINT [ck_membership_subscriptions_validity_days]
GO
ALTER TABLE [dbo].[payroll_entries]  WITH CHECK ADD  CONSTRAINT [ck_payroll_entries_amounts] CHECK  (([base_salary_amount]>=(0) AND [attendance_deduction_amount]>=(0) AND [commission_amount]>=(0) AND [gross_amount]>=(0) AND [net_amount]>=(0)))
GO
ALTER TABLE [dbo].[payroll_entries] CHECK CONSTRAINT [ck_payroll_entries_amounts]
GO
ALTER TABLE [dbo].[payroll_entries]  WITH CHECK ADD  CONSTRAINT [ck_payroll_entries_minutes] CHECK  (([scheduled_minutes]>=(0) AND [worked_minutes]>=(0) AND [absent_days]>=(0)))
GO
ALTER TABLE [dbo].[payroll_entries] CHECK CONSTRAINT [ck_payroll_entries_minutes]
GO
ALTER TABLE [dbo].[payroll_entries]  WITH CHECK ADD  CONSTRAINT [ck_payroll_entries_status] CHECK  (([status]='CANCELLED' OR [status]='PAID' OR [status]='APPROVED' OR [status]='DRAFT'))
GO
ALTER TABLE [dbo].[payroll_entries] CHECK CONSTRAINT [ck_payroll_entries_status]
GO
ALTER TABLE [dbo].[payroll_periods]  WITH CHECK ADD  CONSTRAINT [ck_payroll_periods_amounts] CHECK  (([gross_amount]>=(0) AND [deduction_amount]>=(0) AND [commission_amount]>=(0) AND [net_amount]>=(0)))
GO
ALTER TABLE [dbo].[payroll_periods] CHECK CONSTRAINT [ck_payroll_periods_amounts]
GO
ALTER TABLE [dbo].[payroll_periods]  WITH CHECK ADD  CONSTRAINT [ck_payroll_periods_approval] CHECK  ((([status]='PAID' OR [status]='APPROVED') AND [approved_at_utc] IS NOT NULL AND [approved_by_user_id] IS NOT NULL OR NOT ([status]='PAID' OR [status]='APPROVED')))
GO
ALTER TABLE [dbo].[payroll_periods] CHECK CONSTRAINT [ck_payroll_periods_approval]
GO
ALTER TABLE [dbo].[payroll_periods]  WITH CHECK ADD  CONSTRAINT [ck_payroll_periods_currency_digits] CHECK  (([currency_decimal_digits_snapshot]>=(0) AND [currency_decimal_digits_snapshot]<=(4)))
GO
ALTER TABLE [dbo].[payroll_periods] CHECK CONSTRAINT [ck_payroll_periods_currency_digits]
GO
ALTER TABLE [dbo].[payroll_periods]  WITH CHECK ADD  CONSTRAINT [ck_payroll_periods_dates] CHECK  (([end_date]>=[start_date]))
GO
ALTER TABLE [dbo].[payroll_periods] CHECK CONSTRAINT [ck_payroll_periods_dates]
GO
ALTER TABLE [dbo].[payroll_periods]  WITH CHECK ADD  CONSTRAINT [ck_payroll_periods_payment] CHECK  (([status]='PAID' AND [paid_at_utc] IS NOT NULL AND [paid_by_user_id] IS NOT NULL AND [payment_reference] IS NOT NULL OR [status]<>'PAID' AND [paid_at_utc] IS NULL AND [paid_by_user_id] IS NULL))
GO
ALTER TABLE [dbo].[payroll_periods] CHECK CONSTRAINT [ck_payroll_periods_payment]
GO
ALTER TABLE [dbo].[payroll_periods]  WITH CHECK ADD  CONSTRAINT [ck_payroll_periods_status] CHECK  (([status]='CANCELLED' OR [status]='PAID' OR [status]='APPROVED' OR [status]='DRAFT'))
GO
ALTER TABLE [dbo].[payroll_periods] CHECK CONSTRAINT [ck_payroll_periods_status]
GO
ALTER TABLE [dbo].[pos_held_bills]  WITH CHECK ADD  CONSTRAINT [ck_pos_held_bills_item_count] CHECK  (([item_count]>=(1) AND [item_count]<=(200)))
GO
ALTER TABLE [dbo].[pos_held_bills] CHECK CONSTRAINT [ck_pos_held_bills_item_count]
GO
ALTER TABLE [dbo].[pos_held_bills]  WITH CHECK ADD  CONSTRAINT [ck_pos_held_bills_schema_version] CHECK  (([schema_version]>=(1) AND [schema_version]<=(100)))
GO
ALTER TABLE [dbo].[pos_held_bills] CHECK CONSTRAINT [ck_pos_held_bills_schema_version]
GO
ALTER TABLE [dbo].[pos_held_bills]  WITH CHECK ADD  CONSTRAINT [ck_pos_held_bills_status] CHECK  (([status]='DISCARDED' OR [status]='CONSUMED' OR [status]='ACTIVE'))
GO
ALTER TABLE [dbo].[pos_held_bills] CHECK CONSTRAINT [ck_pos_held_bills_status]
GO
ALTER TABLE [dbo].[products]  WITH CHECK ADD  CONSTRAINT [ck_products_cost_price] CHECK  (([cost_price]>=(0)))
GO
ALTER TABLE [dbo].[products] CHECK CONSTRAINT [ck_products_cost_price]
GO
ALTER TABLE [dbo].[products]  WITH CHECK ADD  CONSTRAINT [ck_products_display_order] CHECK  (([display_order]>=(0) AND [display_order]<=(9999)))
GO
ALTER TABLE [dbo].[products] CHECK CONSTRAINT [ck_products_display_order]
GO
ALTER TABLE [dbo].[products]  WITH CHECK ADD  CONSTRAINT [ck_products_retail_price] CHECK  (([retail_price]>=(0)))
GO
ALTER TABLE [dbo].[products] CHECK CONSTRAINT [ck_products_retail_price]
GO
ALTER TABLE [dbo].[purchase_order_lines]  WITH CHECK ADD  CONSTRAINT [ck_purchase_order_lines_amounts] CHECK  (([unit_cost_snapshot]>=(0) AND [discount_amount]>=(0) AND [tax_amount]>=(0) AND [total_amount]>=(0)))
GO
ALTER TABLE [dbo].[purchase_order_lines] CHECK CONSTRAINT [ck_purchase_order_lines_amounts]
GO
ALTER TABLE [dbo].[purchase_order_lines]  WITH CHECK ADD  CONSTRAINT [ck_purchase_order_lines_display_order] CHECK  (([display_order]>=(0) AND [display_order]<=(9999)))
GO
ALTER TABLE [dbo].[purchase_order_lines] CHECK CONSTRAINT [ck_purchase_order_lines_display_order]
GO
ALTER TABLE [dbo].[purchase_order_lines]  WITH CHECK ADD  CONSTRAINT [ck_purchase_order_lines_quantities] CHECK  (([ordered_quantity]>(0) AND [received_quantity]>=(0) AND [received_quantity]<=[ordered_quantity]))
GO
ALTER TABLE [dbo].[purchase_order_lines] CHECK CONSTRAINT [ck_purchase_order_lines_quantities]
GO
ALTER TABLE [dbo].[purchase_order_status_history]  WITH CHECK ADD  CONSTRAINT [ck_purchase_order_history_from_status] CHECK  (([from_status] IS NULL OR ([from_status]='CANCELLED' OR [from_status]='REJECTED' OR [from_status]='CLOSED' OR [from_status]='RECEIVED' OR [from_status]='PARTIALLY_RECEIVED' OR [from_status]='APPROVED' OR [from_status]='SUBMITTED' OR [from_status]='DRAFT')))
GO
ALTER TABLE [dbo].[purchase_order_status_history] CHECK CONSTRAINT [ck_purchase_order_history_from_status]
GO
ALTER TABLE [dbo].[purchase_order_status_history]  WITH CHECK ADD  CONSTRAINT [ck_purchase_order_history_to_status] CHECK  (([to_status]='CANCELLED' OR [to_status]='REJECTED' OR [to_status]='CLOSED' OR [to_status]='RECEIVED' OR [to_status]='PARTIALLY_RECEIVED' OR [to_status]='APPROVED' OR [to_status]='SUBMITTED' OR [to_status]='DRAFT'))
GO
ALTER TABLE [dbo].[purchase_order_status_history] CHECK CONSTRAINT [ck_purchase_order_history_to_status]
GO
ALTER TABLE [dbo].[purchase_orders]  WITH CHECK ADD  CONSTRAINT [ck_purchase_orders_amounts] CHECK  (([subtotal_amount]>=(0) AND [discount_amount]>=(0) AND [tax_amount]>=(0) AND [total_amount]>=(0)))
GO
ALTER TABLE [dbo].[purchase_orders] CHECK CONSTRAINT [ck_purchase_orders_amounts]
GO
ALTER TABLE [dbo].[purchase_orders]  WITH CHECK ADD  CONSTRAINT [ck_purchase_orders_approved] CHECK  ((NOT ([status]='CLOSED' OR [status]='RECEIVED' OR [status]='PARTIALLY_RECEIVED' OR [status]='APPROVED') OR [approved_at_utc] IS NOT NULL))
GO
ALTER TABLE [dbo].[purchase_orders] CHECK CONSTRAINT [ck_purchase_orders_approved]
GO
ALTER TABLE [dbo].[purchase_orders]  WITH CHECK ADD  CONSTRAINT [ck_purchase_orders_cancelled] CHECK  (([status]<>'CANCELLED' OR [cancelled_at_utc] IS NOT NULL AND [cancellation_reason] IS NOT NULL AND len(ltrim(rtrim([cancellation_reason])))>(0)))
GO
ALTER TABLE [dbo].[purchase_orders] CHECK CONSTRAINT [ck_purchase_orders_cancelled]
GO
ALTER TABLE [dbo].[purchase_orders]  WITH CHECK ADD  CONSTRAINT [ck_purchase_orders_closed] CHECK  (([status]<>'CLOSED' OR [closed_at_utc] IS NOT NULL))
GO
ALTER TABLE [dbo].[purchase_orders] CHECK CONSTRAINT [ck_purchase_orders_closed]
GO
ALTER TABLE [dbo].[purchase_orders]  WITH CHECK ADD  CONSTRAINT [ck_purchase_orders_currency_digits] CHECK  (([currency_decimal_digits_snapshot]>=(0) AND [currency_decimal_digits_snapshot]<=(4)))
GO
ALTER TABLE [dbo].[purchase_orders] CHECK CONSTRAINT [ck_purchase_orders_currency_digits]
GO
ALTER TABLE [dbo].[purchase_orders]  WITH CHECK ADD  CONSTRAINT [ck_purchase_orders_dates] CHECK  (([expected_delivery_date] IS NULL OR [expected_delivery_date]>=[local_order_date]))
GO
ALTER TABLE [dbo].[purchase_orders] CHECK CONSTRAINT [ck_purchase_orders_dates]
GO
ALTER TABLE [dbo].[purchase_orders]  WITH CHECK ADD  CONSTRAINT [ck_purchase_orders_discount_limit] CHECK  (([discount_amount]<=[subtotal_amount]))
GO
ALTER TABLE [dbo].[purchase_orders] CHECK CONSTRAINT [ck_purchase_orders_discount_limit]
GO
ALTER TABLE [dbo].[purchase_orders]  WITH CHECK ADD  CONSTRAINT [ck_purchase_orders_draft_fields] CHECK  (([status]<>'DRAFT' OR [purchase_order_number] IS NULL AND [submitted_at_utc] IS NULL AND [approved_at_utc] IS NULL AND [rejected_at_utc] IS NULL AND [cancelled_at_utc] IS NULL AND [closed_at_utc] IS NULL))
GO
ALTER TABLE [dbo].[purchase_orders] CHECK CONSTRAINT [ck_purchase_orders_draft_fields]
GO
ALTER TABLE [dbo].[purchase_orders]  WITH CHECK ADD  CONSTRAINT [ck_purchase_orders_number] CHECK  (([status]='CANCELLED' OR [status]='DRAFT' OR [purchase_order_number] IS NOT NULL AND len(ltrim(rtrim([purchase_order_number])))>(0)))
GO
ALTER TABLE [dbo].[purchase_orders] CHECK CONSTRAINT [ck_purchase_orders_number]
GO
ALTER TABLE [dbo].[purchase_orders]  WITH CHECK ADD  CONSTRAINT [ck_purchase_orders_rejected] CHECK  (([status]<>'REJECTED' OR [rejected_at_utc] IS NOT NULL AND [rejection_reason] IS NOT NULL AND len(ltrim(rtrim([rejection_reason])))>(0)))
GO
ALTER TABLE [dbo].[purchase_orders] CHECK CONSTRAINT [ck_purchase_orders_rejected]
GO
ALTER TABLE [dbo].[purchase_orders]  WITH CHECK ADD  CONSTRAINT [ck_purchase_orders_status] CHECK  (([status]='CANCELLED' OR [status]='REJECTED' OR [status]='CLOSED' OR [status]='RECEIVED' OR [status]='PARTIALLY_RECEIVED' OR [status]='APPROVED' OR [status]='SUBMITTED' OR [status]='DRAFT'))
GO
ALTER TABLE [dbo].[purchase_orders] CHECK CONSTRAINT [ck_purchase_orders_status]
GO
ALTER TABLE [dbo].[purchase_orders]  WITH CHECK ADD  CONSTRAINT [ck_purchase_orders_submitted] CHECK  ((NOT ([status]='REJECTED' OR [status]='CLOSED' OR [status]='RECEIVED' OR [status]='PARTIALLY_RECEIVED' OR [status]='APPROVED' OR [status]='SUBMITTED') OR [submitted_at_utc] IS NOT NULL))
GO
ALTER TABLE [dbo].[purchase_orders] CHECK CONSTRAINT [ck_purchase_orders_submitted]
GO
ALTER TABLE [dbo].[sales_return_lines]  WITH CHECK ADD  CONSTRAINT [ck_sales_return_lines_amounts] CHECK  (([gross_amount]>=(0) AND [adjustment_amount]>=(0) AND [tax_amount]>=(0) AND [return_total_amount]>=(0) AND [adjustment_amount]<=[gross_amount]))
GO
ALTER TABLE [dbo].[sales_return_lines] CHECK CONSTRAINT [ck_sales_return_lines_amounts]
GO
ALTER TABLE [dbo].[sales_return_lines]  WITH CHECK ADD  CONSTRAINT [ck_sales_return_lines_display_order] CHECK  (([display_order]>=(0) AND [display_order]<=(9999)))
GO
ALTER TABLE [dbo].[sales_return_lines] CHECK CONSTRAINT [ck_sales_return_lines_display_order]
GO
ALTER TABLE [dbo].[sales_return_lines]  WITH CHECK ADD  CONSTRAINT [ck_sales_return_lines_disposition] CHECK  (([disposition]='NO_STOCK_EFFECT' OR [disposition]='DAMAGED' OR [disposition]='RESTOCK'))
GO
ALTER TABLE [dbo].[sales_return_lines] CHECK CONSTRAINT [ck_sales_return_lines_disposition]
GO
ALTER TABLE [dbo].[sales_return_lines]  WITH CHECK ADD  CONSTRAINT [ck_sales_return_lines_quantity] CHECK  (([returned_quantity]>(0) AND ([restock_quantity]>=(0) AND [restock_quantity]<=[returned_quantity])))
GO
ALTER TABLE [dbo].[sales_return_lines] CHECK CONSTRAINT [ck_sales_return_lines_quantity]
GO
ALTER TABLE [dbo].[sales_return_lines]  WITH CHECK ADD  CONSTRAINT [ck_sales_return_lines_restock] CHECK  (([disposition]='RESTOCK' OR [restock_quantity]=(0)))
GO
ALTER TABLE [dbo].[sales_return_lines] CHECK CONSTRAINT [ck_sales_return_lines_restock]
GO
ALTER TABLE [dbo].[sales_return_status_history]  WITH CHECK ADD  CONSTRAINT [ck_sales_return_status_history_from_status] CHECK  (([from_status] IS NULL OR ([from_status]='VOIDED' OR [from_status]='POSTED' OR [from_status]='DRAFT')))
GO
ALTER TABLE [dbo].[sales_return_status_history] CHECK CONSTRAINT [ck_sales_return_status_history_from_status]
GO
ALTER TABLE [dbo].[sales_return_status_history]  WITH CHECK ADD  CONSTRAINT [ck_sales_return_status_history_to_status] CHECK  (([to_status]='VOIDED' OR [to_status]='POSTED' OR [to_status]='DRAFT'))
GO
ALTER TABLE [dbo].[sales_return_status_history] CHECK CONSTRAINT [ck_sales_return_status_history_to_status]
GO
ALTER TABLE [dbo].[sales_returns]  WITH CHECK ADD  CONSTRAINT [ck_sales_returns_amounts] CHECK  (([gross_amount]>=(0) AND [adjustment_amount]>=(0) AND [tax_amount]>=(0) AND [return_total_amount]>=(0) AND [adjustment_amount]<=[gross_amount]))
GO
ALTER TABLE [dbo].[sales_returns] CHECK CONSTRAINT [ck_sales_returns_amounts]
GO
ALTER TABLE [dbo].[sales_returns]  WITH CHECK ADD  CONSTRAINT [ck_sales_returns_currency_digits] CHECK  (([currency_decimal_digits_snapshot]>=(0) AND [currency_decimal_digits_snapshot]<=(4)))
GO
ALTER TABLE [dbo].[sales_returns] CHECK CONSTRAINT [ck_sales_returns_currency_digits]
GO
ALTER TABLE [dbo].[sales_returns]  WITH CHECK ADD  CONSTRAINT [ck_sales_returns_idempotency] CHECK  (([idempotency_key] IS NULL AND [request_hash] IS NULL OR [idempotency_key] IS NOT NULL AND [request_hash] IS NOT NULL))
GO
ALTER TABLE [dbo].[sales_returns] CHECK CONSTRAINT [ck_sales_returns_idempotency]
GO
ALTER TABLE [dbo].[sales_returns]  WITH CHECK ADD  CONSTRAINT [ck_sales_returns_posted_state] CHECK  (([status]<>'POSTED' OR [posted_at_utc] IS NOT NULL))
GO
ALTER TABLE [dbo].[sales_returns] CHECK CONSTRAINT [ck_sales_returns_posted_state]
GO
ALTER TABLE [dbo].[sales_returns]  WITH CHECK ADD  CONSTRAINT [ck_sales_returns_status] CHECK  (([status]='VOIDED' OR [status]='POSTED' OR [status]='DRAFT'))
GO
ALTER TABLE [dbo].[sales_returns] CHECK CONSTRAINT [ck_sales_returns_status]
GO
ALTER TABLE [dbo].[sales_returns]  WITH CHECK ADD  CONSTRAINT [ck_sales_returns_void_state] CHECK  (([status]='VOIDED' AND [voided_at_utc] IS NOT NULL AND [void_reason] IS NOT NULL AND [posted_at_utc] IS NULL OR [status]<>'VOIDED' AND [voided_at_utc] IS NULL AND [void_reason] IS NULL))
GO
ALTER TABLE [dbo].[sales_returns] CHECK CONSTRAINT [ck_sales_returns_void_state]
GO
ALTER TABLE [dbo].[salon_invoices]  WITH CHECK ADD  CONSTRAINT [ck_salon_invoices_adjustment_limits] CHECK  ((([line_adjustment_amount]+[invoice_adjustment_amount])<=[gross_amount]))
GO
ALTER TABLE [dbo].[salon_invoices] CHECK CONSTRAINT [ck_salon_invoices_adjustment_limits]
GO
ALTER TABLE [dbo].[salon_invoices]  WITH CHECK ADD  CONSTRAINT [ck_salon_invoices_commercial_status] CHECK  (([commercial_status]='VOIDED' OR [commercial_status]='POSTED' OR [commercial_status]='DRAFT'))
GO
ALTER TABLE [dbo].[salon_invoices] CHECK CONSTRAINT [ck_salon_invoices_commercial_status]
GO
ALTER TABLE [dbo].[salon_invoices]  WITH CHECK ADD  CONSTRAINT [ck_salon_invoices_completion_idempotency] CHECK  (([completion_idempotency_key] IS NULL AND [completion_request_hash] IS NULL OR [completion_idempotency_key] IS NOT NULL AND [completion_request_hash] IS NOT NULL))
GO
ALTER TABLE [dbo].[salon_invoices] CHECK CONSTRAINT [ck_salon_invoices_completion_idempotency]
GO
ALTER TABLE [dbo].[salon_invoices]  WITH CHECK ADD  CONSTRAINT [ck_salon_invoices_currency_digits] CHECK  (([currency_decimal_digits_snapshot]>=(0) AND [currency_decimal_digits_snapshot]<=(4)))
GO
ALTER TABLE [dbo].[salon_invoices] CHECK CONSTRAINT [ck_salon_invoices_currency_digits]
GO
ALTER TABLE [dbo].[salon_invoices]  WITH CHECK ADD  CONSTRAINT [ck_salon_invoices_customer_snapshots] CHECK  (([customer_id] IS NULL OR [customer_code_snapshot] IS NOT NULL AND [customer_name_snapshot] IS NOT NULL AND [customer_mobile_snapshot] IS NOT NULL))
GO
ALTER TABLE [dbo].[salon_invoices] CHECK CONSTRAINT [ck_salon_invoices_customer_snapshots]
GO
ALTER TABLE [dbo].[salon_invoices]  WITH CHECK ADD  CONSTRAINT [ck_salon_invoices_draft_state] CHECK  (([commercial_status]<>'DRAFT' OR [invoice_number] IS NULL AND [posted_at_utc] IS NULL AND [voided_at_utc] IS NULL AND [paid_amount]=(0) AND [refunded_amount]=(0) AND [settlement_status]='UNPAID'))
GO
ALTER TABLE [dbo].[salon_invoices] CHECK CONSTRAINT [ck_salon_invoices_draft_state]
GO
ALTER TABLE [dbo].[salon_invoices]  WITH CHECK ADD  CONSTRAINT [ck_salon_invoices_identity] CHECK  (([commercial_status]='DRAFT' OR [customer_id] IS NOT NULL OR [guest_name] IS NOT NULL AND len(ltrim(rtrim([guest_name])))>(0)))
GO
ALTER TABLE [dbo].[salon_invoices] CHECK CONSTRAINT [ck_salon_invoices_identity]
GO
ALTER TABLE [dbo].[salon_invoices]  WITH CHECK ADD  CONSTRAINT [ck_salon_invoices_payment_totals] CHECK  (([refunded_amount]<=[paid_amount] AND [balance_due_amount]=([grand_total_amount]-[paid_amount])))
GO
ALTER TABLE [dbo].[salon_invoices] CHECK CONSTRAINT [ck_salon_invoices_payment_totals]
GO
ALTER TABLE [dbo].[salon_invoices]  WITH CHECK ADD  CONSTRAINT [ck_salon_invoices_pos_no] CHECK  (([pos_no]>(0)))
GO
ALTER TABLE [dbo].[salon_invoices] CHECK CONSTRAINT [ck_salon_invoices_pos_no]
GO
ALTER TABLE [dbo].[salon_invoices]  WITH CHECK ADD  CONSTRAINT [ck_salon_invoices_posted_state] CHECK  (([commercial_status]='DRAFT' OR [invoice_number] IS NOT NULL AND [posted_at_utc] IS NOT NULL AND [balance_due_amount]=(0)))
GO
ALTER TABLE [dbo].[salon_invoices] CHECK CONSTRAINT [ck_salon_invoices_posted_state]
GO
ALTER TABLE [dbo].[salon_invoices]  WITH CHECK ADD  CONSTRAINT [ck_salon_invoices_settlement_status] CHECK  (([settlement_status]='REFUNDED' OR [settlement_status]='PARTIALLY_REFUNDED' OR [settlement_status]='PAID' OR [settlement_status]='UNPAID'))
GO
ALTER TABLE [dbo].[salon_invoices] CHECK CONSTRAINT [ck_salon_invoices_settlement_status]
GO
ALTER TABLE [dbo].[salon_invoices]  WITH CHECK ADD  CONSTRAINT [ck_salon_invoices_settlement_totals] CHECK  (([settlement_status]='UNPAID' AND [commercial_status]='DRAFT' AND [paid_amount]=(0) AND [refunded_amount]=(0) OR [settlement_status]='PAID' AND [paid_amount]=[grand_total_amount] AND [refunded_amount]=(0) OR [settlement_status]='PARTIALLY_REFUNDED' AND [paid_amount]=[grand_total_amount] AND [refunded_amount]>(0) AND [refunded_amount]<[paid_amount] OR [settlement_status]='REFUNDED' AND [paid_amount]=[grand_total_amount] AND [refunded_amount]=[paid_amount]))
GO
ALTER TABLE [dbo].[salon_invoices] CHECK CONSTRAINT [ck_salon_invoices_settlement_totals]
GO
ALTER TABLE [dbo].[salon_invoices]  WITH CHECK ADD  CONSTRAINT [ck_salon_invoices_source] CHECK  (([source]='APPOINTMENT' OR [source]='POS'))
GO
ALTER TABLE [dbo].[salon_invoices] CHECK CONSTRAINT [ck_salon_invoices_source]
GO
ALTER TABLE [dbo].[salon_invoices]  WITH CHECK ADD  CONSTRAINT [ck_salon_invoices_totals_nonnegative] CHECK  (([gross_amount]>=(0) AND [line_adjustment_amount]>=(0) AND [invoice_adjustment_amount]>=(0) AND [taxable_amount]>=(0) AND [tax_amount]>=(0) AND [grand_total_amount]>=(0) AND [paid_amount]>=(0) AND [refunded_amount]>=(0) AND [balance_due_amount]>=(0)))
GO
ALTER TABLE [dbo].[salon_invoices] CHECK CONSTRAINT [ck_salon_invoices_totals_nonnegative]
GO
ALTER TABLE [dbo].[salon_invoices]  WITH CHECK ADD  CONSTRAINT [ck_salon_invoices_void_state] CHECK  (([commercial_status]='VOIDED' AND [voided_at_utc] IS NOT NULL AND [void_reason] IS NOT NULL OR [commercial_status]<>'VOIDED' AND [voided_at_utc] IS NULL AND [void_reason] IS NULL))
GO
ALTER TABLE [dbo].[salon_invoices] CHECK CONSTRAINT [ck_salon_invoices_void_state]
GO
ALTER TABLE [dbo].[salon_invoices]  WITH CHECK ADD  CONSTRAINT [ck_salon_invoices_zero_total] CHECK  (([grand_total_amount]<>(0) OR [paid_amount]=(0) AND ([commercial_status]='DRAFT' OR [settlement_status]='PAID')))
GO
ALTER TABLE [dbo].[salon_invoices] CHECK CONSTRAINT [ck_salon_invoices_zero_total]
GO
ALTER TABLE [dbo].[salon_settings]  WITH CHECK ADD  CONSTRAINT [ck_salon_settings_currency_decimal_digits] CHECK  (([currency_decimal_digits]>=(0) AND [currency_decimal_digits]<=(4)))
GO
ALTER TABLE [dbo].[salon_settings] CHECK CONSTRAINT [ck_salon_settings_currency_decimal_digits]
GO
ALTER TABLE [dbo].[salon_settings]  WITH CHECK ADD  CONSTRAINT [ck_salon_settings_fiscal_day] CHECK  (([fiscal_year_start_day]>=(1) AND [fiscal_year_start_day]<=(31)))
GO
ALTER TABLE [dbo].[salon_settings] CHECK CONSTRAINT [ck_salon_settings_fiscal_day]
GO
ALTER TABLE [dbo].[salon_settings]  WITH CHECK ADD  CONSTRAINT [ck_salon_settings_fiscal_month] CHECK  (([fiscal_year_start_month]>=(1) AND [fiscal_year_start_month]<=(12)))
GO
ALTER TABLE [dbo].[salon_settings] CHECK CONSTRAINT [ck_salon_settings_fiscal_month]
GO
ALTER TABLE [dbo].[salon_settings]  WITH CHECK ADD  CONSTRAINT [ck_salon_settings_rounding_decimal_digits] CHECK  (([invoice_rounding_decimal_digits]>=(0) AND [invoice_rounding_decimal_digits]<=(4)))
GO
ALTER TABLE [dbo].[salon_settings] CHECK CONSTRAINT [ck_salon_settings_rounding_decimal_digits]
GO
ALTER TABLE [dbo].[salon_settings]  WITH CHECK ADD  CONSTRAINT [ck_salon_settings_week_start_day] CHECK  (([week_start_day]>=(0) AND [week_start_day]<=(6)))
GO
ALTER TABLE [dbo].[salon_settings] CHECK CONSTRAINT [ck_salon_settings_week_start_day]
GO
ALTER TABLE [dbo].[service_categories]  WITH CHECK ADD  CONSTRAINT [ck_service_categories_display_order] CHECK  (([display_order]>=(0) AND [display_order]<=(9999)))
GO
ALTER TABLE [dbo].[service_categories] CHECK CONSTRAINT [ck_service_categories_display_order]
GO
ALTER TABLE [dbo].[service_package_items]  WITH CHECK ADD  CONSTRAINT [ck_service_package_items_display_order] CHECK  (([display_order]>=(0) AND [display_order]<=(9999)))
GO
ALTER TABLE [dbo].[service_package_items] CHECK CONSTRAINT [ck_service_package_items_display_order]
GO
ALTER TABLE [dbo].[service_package_items]  WITH CHECK ADD  CONSTRAINT [ck_service_package_items_quantity] CHECK  (([allowed_quantity]>=(1) AND [allowed_quantity]<=(999)))
GO
ALTER TABLE [dbo].[service_package_items] CHECK CONSTRAINT [ck_service_package_items_quantity]
GO
ALTER TABLE [dbo].[service_package_items]  WITH CHECK ADD  CONSTRAINT [ck_service_package_items_validity_override] CHECK  (([validity_days_override] IS NULL OR [validity_days_override]>=(1) AND [validity_days_override]<=(3650)))
GO
ALTER TABLE [dbo].[service_package_items] CHECK CONSTRAINT [ck_service_package_items_validity_override]
GO
ALTER TABLE [dbo].[service_packages]  WITH CHECK ADD  CONSTRAINT [ck_service_packages_display_order] CHECK  (([display_order]>=(0) AND [display_order]<=(9999)))
GO
ALTER TABLE [dbo].[service_packages] CHECK CONSTRAINT [ck_service_packages_display_order]
GO
ALTER TABLE [dbo].[service_packages]  WITH CHECK ADD  CONSTRAINT [ck_service_packages_price] CHECK  (([price]>=(0)))
GO
ALTER TABLE [dbo].[service_packages] CHECK CONSTRAINT [ck_service_packages_price]
GO
ALTER TABLE [dbo].[service_packages]  WITH CHECK ADD  CONSTRAINT [ck_service_packages_validity_days] CHECK  (([validity_days]>=(1) AND [validity_days]<=(3650)))
GO
ALTER TABLE [dbo].[service_packages] CHECK CONSTRAINT [ck_service_packages_validity_days]
GO
ALTER TABLE [dbo].[services]  WITH CHECK ADD  CONSTRAINT [ck_services_display_order] CHECK  (([display_order]>=(0) AND [display_order]<=(9999)))
GO
ALTER TABLE [dbo].[services] CHECK CONSTRAINT [ck_services_display_order]
GO
ALTER TABLE [dbo].[services]  WITH CHECK ADD  CONSTRAINT [ck_services_duration_minutes] CHECK  (([duration_minutes]>=(0) AND [duration_minutes]<=(720)))
GO
ALTER TABLE [dbo].[services] CHECK CONSTRAINT [ck_services_duration_minutes]
GO
ALTER TABLE [dbo].[services]  WITH CHECK ADD  CONSTRAINT [ck_services_price] CHECK  (([price]>=(0)))
GO
ALTER TABLE [dbo].[services] CHECK CONSTRAINT [ck_services_price]
GO
ALTER TABLE [dbo].[stock_movements]  WITH CHECK ADD  CONSTRAINT [ck_stock_movements_costs] CHECK  (([unit_cost_snapshot]>=(0) AND [average_cost_before]>=(0) AND [average_cost_after]>=(0)))
GO
ALTER TABLE [dbo].[stock_movements] CHECK CONSTRAINT [ck_stock_movements_costs]
GO
ALTER TABLE [dbo].[stock_movements]  WITH CHECK ADD  CONSTRAINT [ck_stock_movements_delta] CHECK  (([quantity_delta]<>(0)))
GO
ALTER TABLE [dbo].[stock_movements] CHECK CONSTRAINT [ck_stock_movements_delta]
GO
ALTER TABLE [dbo].[stock_movements]  WITH CHECK ADD  CONSTRAINT [ck_stock_movements_quantities] CHECK  (([quantity_before]>=(0) AND [quantity_after]>=(0) AND [quantity_after]=([quantity_before]+[quantity_delta])))
GO
ALTER TABLE [dbo].[stock_movements] CHECK CONSTRAINT [ck_stock_movements_quantities]
GO
ALTER TABLE [dbo].[stock_transactions]  WITH CHECK ADD  CONSTRAINT [ck_stock_transactions_reason] CHECK  ((NOT ([transaction_type]='CUSTOMER_RETURN' OR [transaction_type]='POS_VOID' OR [transaction_type]='SUPPLIER_RETURN' OR [transaction_type]='DAMAGE_WASTAGE' OR [transaction_type]='MANUAL_ADJUSTMENT' OR [transaction_type]='PURCHASE_RECEIPT_REVERSAL') OR [reason] IS NOT NULL AND len(ltrim(rtrim([reason])))>(0)))
GO
ALTER TABLE [dbo].[stock_transactions] CHECK CONSTRAINT [ck_stock_transactions_reason]
GO
ALTER TABLE [dbo].[stock_transactions]  WITH CHECK ADD  CONSTRAINT [ck_stock_transactions_reference_type] CHECK  (([source_reference_type]='OPENING_BALANCE' OR [source_reference_type]='INVOICE' OR [source_reference_type]='INVENTORY_TRANSFER' OR [source_reference_type]='INVENTORY_ADJUSTMENT' OR [source_reference_type]='GOODS_RECEIPT'))
GO
ALTER TABLE [dbo].[stock_transactions] CHECK CONSTRAINT [ck_stock_transactions_reference_type]
GO
ALTER TABLE [dbo].[stock_transactions]  WITH CHECK ADD  CONSTRAINT [ck_stock_transactions_reversal] CHECK  ((NOT ([transaction_type]='POS_VOID' OR [transaction_type]='PURCHASE_RECEIPT_REVERSAL') OR [reverses_transaction_id] IS NOT NULL))
GO
ALTER TABLE [dbo].[stock_transactions] CHECK CONSTRAINT [ck_stock_transactions_reversal]
GO
ALTER TABLE [dbo].[stock_transactions]  WITH CHECK ADD  CONSTRAINT [ck_stock_transactions_type] CHECK  (([transaction_type]='CUSTOMER_RETURN' OR [transaction_type]='POS_VOID' OR [transaction_type]='POS_SALE' OR [transaction_type]='SUPPLIER_RETURN' OR [transaction_type]='TRANSFER_IN' OR [transaction_type]='TRANSFER_OUT' OR [transaction_type]='DAMAGE_WASTAGE' OR [transaction_type]='MANUAL_ADJUSTMENT' OR [transaction_type]='PURCHASE_RECEIPT_REVERSAL' OR [transaction_type]='PURCHASE_RECEIPT' OR [transaction_type]='OPENING_BALANCE'))
GO
ALTER TABLE [dbo].[stock_transactions] CHECK CONSTRAINT [ck_stock_transactions_type]
GO
ALTER TABLE [dbo].[suppliers]  WITH CHECK ADD  CONSTRAINT [ck_suppliers_payment_terms_days] CHECK  (([payment_terms_days]>=(0) AND [payment_terms_days]<=(3650)))
GO
ALTER TABLE [dbo].[suppliers] CHECK CONSTRAINT [ck_suppliers_payment_terms_days]
GO
ALTER TABLE [dbo].[user_role_assignments]  WITH CHECK ADD  CONSTRAINT [ck_user_role_assignment_scope] CHECK  (([scope_type]='SALON' AND [branch_id] IS NULL AND [scope_id]=[salon_id] OR [scope_type]='BRANCH' AND [branch_id] IS NOT NULL AND [scope_id]=[branch_id]))
GO
ALTER TABLE [dbo].[user_role_assignments] CHECK CONSTRAINT [ck_user_role_assignment_scope]
GO
USE [master]
GO
ALTER DATABASE [KeifacSalonDB] SET  READ_WRITE 
GO
