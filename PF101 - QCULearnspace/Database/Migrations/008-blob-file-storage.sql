SET @column_exists = (
	SELECT COUNT(*) FROM information_schema.COLUMNS
	WHERE TABLE_SCHEMA = DATABASE() AND TABLE_NAME = 'learning_materials' AND COLUMN_NAME = 'file_name'
);
SET @migration_sql = IF(@column_exists = 0,
	'ALTER TABLE learning_materials ADD COLUMN file_name VARCHAR(255) NULL',
	'SELECT 1');
PREPARE blob_storage_statement FROM @migration_sql;
EXECUTE blob_storage_statement;
DEALLOCATE PREPARE blob_storage_statement;

SET @column_exists = (
	SELECT COUNT(*) FROM information_schema.COLUMNS
	WHERE TABLE_SCHEMA = DATABASE() AND TABLE_NAME = 'learning_materials' AND COLUMN_NAME = 'file_data'
);
SET @migration_sql = IF(@column_exists = 0,
	'ALTER TABLE learning_materials ADD COLUMN file_data LONGBLOB NULL',
	'SELECT 1');
PREPARE blob_storage_statement FROM @migration_sql;
EXECUTE blob_storage_statement;
DEALLOCATE PREPARE blob_storage_statement;

SET @column_exists = (
	SELECT COUNT(*) FROM information_schema.COLUMNS
	WHERE TABLE_SCHEMA = DATABASE() AND TABLE_NAME = 'activities' AND COLUMN_NAME = 'blobs'
);
SET @migration_sql = IF(@column_exists = 0,
	'ALTER TABLE activities ADD COLUMN blobs MEDIUMBLOB NULL',
	'SELECT 1');
PREPARE blob_storage_statement FROM @migration_sql;
EXECUTE blob_storage_statement;
DEALLOCATE PREPARE blob_storage_statement;

SET @column_exists = (
	SELECT COUNT(*) FROM information_schema.COLUMNS
	WHERE TABLE_SCHEMA = DATABASE() AND TABLE_NAME = 'activities' AND COLUMN_NAME = 'attachment_name'
);
SET @migration_sql = IF(@column_exists = 0,
	'ALTER TABLE activities ADD COLUMN attachment_name VARCHAR(255) NULL',
	'SELECT 1');
PREPARE blob_storage_statement FROM @migration_sql;
EXECUTE blob_storage_statement;
DEALLOCATE PREPARE blob_storage_statement;

SET @column_exists = (
	SELECT COUNT(*) FROM information_schema.COLUMNS
	WHERE TABLE_SCHEMA = DATABASE() AND TABLE_NAME = 'users' AND COLUMN_NAME = 'profile_photo_data'
);
SET @migration_sql = IF(@column_exists = 0,
	'ALTER TABLE users ADD COLUMN profile_photo_data MEDIUMBLOB NULL',
	'SELECT 1');
PREPARE blob_storage_statement FROM @migration_sql;
EXECUTE blob_storage_statement;
DEALLOCATE PREPARE blob_storage_statement;
