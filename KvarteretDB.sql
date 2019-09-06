-- --------------------------------------------------------
-- Host:                         kvarteretpersonaldev.cixv2ikiu8uj.eu-north-1.rds.amazonaws.com
-- Server version:               5.7.26-log - Source distribution
-- Server OS:                    Linux
-- HeidiSQL Version:             9.5.0.5196
-- --------------------------------------------------------

/*!40101 SET @OLD_CHARACTER_SET_CLIENT=@@CHARACTER_SET_CLIENT */;
/*!40101 SET NAMES utf8 */;
/*!50503 SET NAMES utf8mb4 */;
/*!40014 SET @OLD_FOREIGN_KEY_CHECKS=@@FOREIGN_KEY_CHECKS, FOREIGN_KEY_CHECKS=0 */;
/*!40101 SET @OLD_SQL_MODE=@@SQL_MODE, SQL_MODE='NO_AUTO_VALUE_ON_ZERO' */;


-- Dumping database structure for kvarteretpersonaldev
CREATE DATABASE IF NOT EXISTS `kvarteretpersonaldev` /*!40100 DEFAULT CHARACTER SET latin1 */;
USE `kvarteretpersonaldev`;

-- Dumping structure for table kvarteretpersonaldev.grupper
CREATE TABLE IF NOT EXISTS `grupper` (
  `id` int(11) NOT NULL AUTO_INCREMENT,
  `opprettet` datetime NOT NULL,
  `navn` text NOT NULL,
  `beskrivelse` text NOT NULL,
  `aktiv` tinyint(4) NOT NULL DEFAULT '0',
  `aktiv_til_og_med` int(11) NOT NULL,
  `id_overgruppe` int(11) DEFAULT NULL,
  PRIMARY KEY (`id`),
  KEY `FK_id_overgruppe` (`id_overgruppe`),
  CONSTRAINT `FK_id_overgruppe` FOREIGN KEY (`id_overgruppe`) REFERENCES `grupper` (`id`) ON DELETE SET NULL ON UPDATE CASCADE
) ENGINE=InnoDB AUTO_INCREMENT=2 DEFAULT CHARSET=latin1;

-- Data exporting was unselected.
-- Dumping structure for table kvarteretpersonaldev.grupper_admin_kobling
CREATE TABLE IF NOT EXISTS `grupper_admin_kobling` (
  `id_user` int(11) NOT NULL,
  `id_gruppe` int(11) NOT NULL,
  PRIMARY KEY (`id_user`,`id_gruppe`),
  KEY `FK-id_personal` (`id_gruppe`),
  CONSTRAINT `grupper_admin_kobling_id_gruppe` FOREIGN KEY (`id_gruppe`) REFERENCES `grupper` (`id`) ON DELETE CASCADE ON UPDATE CASCADE,
  CONSTRAINT `grupper_admin_kobling_id_user` FOREIGN KEY (`id_user`) REFERENCES `personal` (`id`) ON DELETE CASCADE ON UPDATE CASCADE
) ENGINE=InnoDB DEFAULT CHARSET=latin1 ROW_FORMAT=DYNAMIC;

-- Data exporting was unselected.
-- Dumping structure for table kvarteretpersonaldev.grupper_kurs_kobling
CREATE TABLE IF NOT EXISTS `grupper_kurs_kobling` (
  `id_kurs` int(11) NOT NULL,
  `id_gruppe` int(11) NOT NULL,
  PRIMARY KEY (`id_kurs`,`id_gruppe`),
  KEY `FK-id_personal` (`id_gruppe`),
  CONSTRAINT `grupper_kurs_kobling_id_gruppe` FOREIGN KEY (`id_gruppe`) REFERENCES `grupper` (`id`) ON DELETE CASCADE ON UPDATE CASCADE,
  CONSTRAINT `grupper_kurs_kobling_id_kurs` FOREIGN KEY (`id_kurs`) REFERENCES `kurs` (`id`) ON DELETE CASCADE ON UPDATE CASCADE
) ENGINE=InnoDB DEFAULT CHARSET=latin1 ROW_FORMAT=DYNAMIC;

-- Data exporting was unselected.
-- Dumping structure for table kvarteretpersonaldev.historie
CREATE TABLE IF NOT EXISTS `historie` (
  `id` int(11) NOT NULL AUTO_INCREMENT,
  `verv` text NOT NULL,
  `opprettet` datetime NOT NULL DEFAULT CURRENT_TIMESTAMP,
  `id_personal` int(11) NOT NULL,
  `id_gruppe` int(11) NOT NULL,
  `id_verv` int(11) DEFAULT NULL,
  `semester` int(11) NOT NULL,
  `signert_kontrakt` tinyint(4) NOT NULL DEFAULT '0',
  PRIMARY KEY (`id`),
  KEY `FK-id_personal` (`id_personal`),
  KEY `historie-id-gruppe` (`id_gruppe`),
  KEY `historie-id-verv` (`id_verv`),
  CONSTRAINT `FK-id_personal` FOREIGN KEY (`id_personal`) REFERENCES `personal` (`id`) ON DELETE CASCADE ON UPDATE CASCADE,
  CONSTRAINT `historie-id-gruppe` FOREIGN KEY (`id_gruppe`) REFERENCES `grupper` (`id`) ON UPDATE CASCADE,
  CONSTRAINT `historie-id-verv` FOREIGN KEY (`id_verv`) REFERENCES `verv` (`id`) ON UPDATE CASCADE
) ENGINE=InnoDB AUTO_INCREMENT=3 DEFAULT CHARSET=latin1;

-- Data exporting was unselected.
-- Dumping structure for table kvarteretpersonaldev.historie_kurs
CREATE TABLE IF NOT EXISTS `historie_kurs` (
  `id` int(11) NOT NULL AUTO_INCREMENT,
  `opprettet` datetime NOT NULL DEFAULT CURRENT_TIMESTAMP,
  `id_personal` int(11) NOT NULL,
  `id_kurs` int(11) NOT NULL,
  `gjennomfort_dato` int(11) NOT NULL,
  PRIMARY KEY (`id`),
  KEY `FK-id_personal` (`id_personal`),
  KEY `historiekurs-id-kurs` (`id_kurs`),
  CONSTRAINT `historie_kurs_ibfk_1` FOREIGN KEY (`id_personal`) REFERENCES `personal` (`id`) ON DELETE CASCADE ON UPDATE CASCADE,
  CONSTRAINT `historiekurs-id-kurs` FOREIGN KEY (`id_kurs`) REFERENCES `kurs` (`id`) ON UPDATE CASCADE
) ENGINE=InnoDB AUTO_INCREMENT=2 DEFAULT CHARSET=latin1 ROW_FORMAT=DYNAMIC;

-- Data exporting was unselected.
-- Dumping structure for table kvarteretpersonaldev.kurs
CREATE TABLE IF NOT EXISTS `kurs` (
  `id` int(11) NOT NULL AUTO_INCREMENT,
  `opprettet` datetime NOT NULL DEFAULT CURRENT_TIMESTAMP,
  `navn` text NOT NULL,
  `beskrivelse` text NOT NULL,
  PRIMARY KEY (`id`)
) ENGINE=InnoDB AUTO_INCREMENT=2 DEFAULT CHARSET=latin1;

-- Data exporting was unselected.
-- Dumping structure for table kvarteretpersonaldev.paarorende
CREATE TABLE IF NOT EXISTS `paarorende` (
  `id` int(11) NOT NULL AUTO_INCREMENT,
  `opprettet` datetime NOT NULL DEFAULT CURRENT_TIMESTAMP,
  `id_personal` int(11) NOT NULL,
  `navn` text NOT NULL,
  `telefon` text NOT NULL,
  PRIMARY KEY (`id`),
  KEY `FK-id_personal` (`id_personal`),
  CONSTRAINT `paarorende_ibfk_1` FOREIGN KEY (`id_personal`) REFERENCES `personal` (`id`) ON DELETE CASCADE ON UPDATE CASCADE
) ENGINE=InnoDB AUTO_INCREMENT=3 DEFAULT CHARSET=latin1 ROW_FORMAT=DYNAMIC;

-- Data exporting was unselected.
-- Dumping structure for table kvarteretpersonaldev.personal
CREATE TABLE IF NOT EXISTS `personal` (
  `id` int(11) NOT NULL AUTO_INCREMENT,
  `opprettet` datetime NOT NULL DEFAULT '0000-00-00 00:00:00',
  `fornavn` text NOT NULL,
  `etternavn` text NOT NULL,
  `epost` text NOT NULL,
  `kjonn` text NOT NULL,
  `gateadresse` text NOT NULL,
  `telefon` text NOT NULL,
  `brukerkonto` int(11) DEFAULT NULL,
  `postnummerid` int(11) DEFAULT NULL,
  `fodselsdato` datetime DEFAULT NULL,
  `arb_status` int(11) DEFAULT NULL,
  PRIMARY KEY (`id`)
) ENGINE=InnoDB AUTO_INCREMENT=2 DEFAULT CHARSET=latin1;

-- Data exporting was unselected.
-- Dumping structure for table kvarteretpersonaldev.personal_bilde
CREATE TABLE IF NOT EXISTS `personal_bilde` (
  `id` int(11) NOT NULL AUTO_INCREMENT,
  `opprettet` datetime NOT NULL DEFAULT CURRENT_TIMESTAMP,
  `id_personal` int(11) NOT NULL,
  `sha1` text NOT NULL,
  `filetype` text NOT NULL,
  PRIMARY KEY (`id`),
  KEY `FK-id_personal` (`id_personal`),
  CONSTRAINT `personal_bilde_ibfk_1` FOREIGN KEY (`id_personal`) REFERENCES `personal` (`id`) ON DELETE CASCADE ON UPDATE CASCADE
) ENGINE=InnoDB AUTO_INCREMENT=3 DEFAULT CHARSET=latin1 ROW_FORMAT=DYNAMIC;

-- Data exporting was unselected.
-- Dumping structure for table kvarteretpersonaldev.personal_fil
CREATE TABLE IF NOT EXISTS `personal_fil` (
  `id` int(11) NOT NULL AUTO_INCREMENT,
  `opprettet` datetime NOT NULL DEFAULT CURRENT_TIMESTAMP,
  `id_personal` int(11) NOT NULL,
  `filename` text NOT NULL,
  `gruppekobling` int(11) DEFAULT NULL,
  `filetype` text NOT NULL,
  PRIMARY KEY (`id`),
  KEY `FK-id_personal` (`id_personal`),
  KEY `personal_fil_gruppekobling` (`gruppekobling`),
  CONSTRAINT `personal_fil_gruppekobling` FOREIGN KEY (`gruppekobling`) REFERENCES `grupper` (`id`) ON DELETE SET NULL ON UPDATE CASCADE,
  CONSTRAINT `personal_fil_ibfk_1` FOREIGN KEY (`id_personal`) REFERENCES `personal` (`id`) ON DELETE CASCADE ON UPDATE CASCADE
) ENGINE=InnoDB AUTO_INCREMENT=3 DEFAULT CHARSET=latin1 ROW_FORMAT=DYNAMIC;

-- Data exporting was unselected.
-- Dumping structure for table kvarteretpersonaldev.personal_kort
CREATE TABLE IF NOT EXISTS `personal_kort` (
  `id` int(11) NOT NULL AUTO_INCREMENT,
  `opprettet` datetime NOT NULL DEFAULT CURRENT_TIMESTAMP,
  `id_personal` int(11) NOT NULL,
  `kortnummer` text NOT NULL,
  PRIMARY KEY (`id`),
  KEY `FK-id_personal` (`id_personal`),
  CONSTRAINT `personal_kort_ibfk_1` FOREIGN KEY (`id_personal`) REFERENCES `personal` (`id`) ON DELETE CASCADE ON UPDATE CASCADE
) ENGINE=InnoDB AUTO_INCREMENT=3 DEFAULT CHARSET=latin1 ROW_FORMAT=DYNAMIC;

-- Data exporting was unselected.
-- Dumping structure for table kvarteretpersonaldev.verv
CREATE TABLE IF NOT EXISTS `verv` (
  `id` int(11) NOT NULL AUTO_INCREMENT,
  `opprettet` datetime NOT NULL DEFAULT CURRENT_TIMESTAMP,
  `id_gruppe` int(11) NOT NULL,
  `pingvinpoeng` int(11) NOT NULL,
  `verv` text NOT NULL,
  PRIMARY KEY (`id`),
  KEY `FK-id_personal` (`id_gruppe`),
  CONSTRAINT `verv-id-gruppe` FOREIGN KEY (`id_gruppe`) REFERENCES `grupper` (`id`) ON UPDATE CASCADE
) ENGINE=InnoDB AUTO_INCREMENT=2 DEFAULT CHARSET=latin1 ROW_FORMAT=DYNAMIC;

-- Data exporting was unselected.
/*!40101 SET SQL_MODE=IFNULL(@OLD_SQL_MODE, '') */;
/*!40014 SET FOREIGN_KEY_CHECKS=IF(@OLD_FOREIGN_KEY_CHECKS IS NULL, 1, @OLD_FOREIGN_KEY_CHECKS) */;
/*!40101 SET CHARACTER_SET_CLIENT=@OLD_CHARACTER_SET_CLIENT */;
