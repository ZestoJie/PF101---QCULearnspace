USE `qculearnspace`;

-- Existing rows that only referenced local files cannot be converted to BLOBs by this migration.
-- Import the original file bytes into the corresponding BLOB columns before dropping path columns if needed.

SET @column_exists = (
  SELECT COUNT(*) FROM information_schema.COLUMNS
  WHERE TABLE_SCHEMA = DATABASE() AND TABLE_NAME = 'activities' AND COLUMN_NAME = 'attachment_path'
);
SET @migration_sql = IF(@column_exists > 0,
  'ALTER TABLE `activities` DROP COLUMN `attachment_path`',
  'SELECT 1');
PREPARE remove_path_statement FROM @migration_sql;
EXECUTE remove_path_statement;
DEALLOCATE PREPARE remove_path_statement;

SET @column_exists = (
  SELECT COUNT(*) FROM information_schema.COLUMNS
  WHERE TABLE_SCHEMA = DATABASE() AND TABLE_NAME = 'learning_materials' AND COLUMN_NAME = 'file_path'
);
SET @migration_sql = IF(@column_exists > 0,
  'ALTER TABLE `learning_materials` DROP COLUMN `file_path`',
  'SELECT 1');
PREPARE remove_path_statement FROM @migration_sql;
EXECUTE remove_path_statement;
DEALLOCATE PREPARE remove_path_statement;

SET @column_exists = (
  SELECT COUNT(*) FROM information_schema.COLUMNS
  WHERE TABLE_SCHEMA = DATABASE() AND TABLE_NAME = 'submissions' AND COLUMN_NAME = 'file_path'
);
SET @migration_sql = IF(@column_exists > 0,
  'ALTER TABLE `submissions` DROP COLUMN `file_path`',
  'SELECT 1');
PREPARE remove_path_statement FROM @migration_sql;
EXECUTE remove_path_statement;
DEALLOCATE PREPARE remove_path_statement;

SET @column_exists = (
  SELECT COUNT(*) FROM information_schema.COLUMNS
  WHERE TABLE_SCHEMA = DATABASE() AND TABLE_NAME = 'users' AND COLUMN_NAME = 'profile_photo_path'
);
SET @migration_sql = IF(@column_exists > 0,
  'ALTER TABLE `users` DROP COLUMN `profile_photo_path`',
  'SELECT 1');
PREPARE remove_path_statement FROM @migration_sql;
EXECUTE remove_path_statement;
DEALLOCATE PREPARE remove_path_statement;
