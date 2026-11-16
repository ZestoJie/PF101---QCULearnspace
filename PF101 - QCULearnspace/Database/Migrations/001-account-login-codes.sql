ALTER TABLE users
	ADD COLUMN login_code VARCHAR(64) NULL;

UPDATE users u
INNER JOIN roles r ON r.role_id = u.role_id
SET u.login_code = CONCAT(
	CASE LOWER(r.role_name)
		WHEN 'student' THEN 'S-'
		WHEN 'instructor' THEN 'F-'
		WHEN 'admin' THEN 'ADMIN-'
		ELSE 'U-'
	END,
	LPAD(u.user_id, 6, '0')
)
WHERE u.login_code IS NULL;

ALTER TABLE users
	MODIFY COLUMN login_code VARCHAR(64) NOT NULL,
	ADD UNIQUE INDEX UX_users_login_code (login_code);

SET @email_definition = (
	SELECT CONCAT(
		COLUMN_TYPE,
		IF(CHARACTER_SET_NAME IS NULL, '', CONCAT(' CHARACTER SET ', CHARACTER_SET_NAME)),
		IF(COLLATION_NAME IS NULL, '', CONCAT(' COLLATE ', COLLATION_NAME)),
		' NULL'
	)
	FROM information_schema.COLUMNS
	WHERE TABLE_SCHEMA = DATABASE()
	  AND TABLE_NAME = 'users'
	  AND COLUMN_NAME = 'email'
	LIMIT 1
);
SET @email_alter = CONCAT('ALTER TABLE users MODIFY COLUMN email ', @email_definition);
PREPARE email_statement FROM @email_alter;
EXECUTE email_statement;
DEALLOCATE PREPARE email_statement;