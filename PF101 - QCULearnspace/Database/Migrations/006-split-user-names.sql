ALTER TABLE users
	ADD COLUMN first_name VARCHAR(100) NULL,
	ADD COLUMN middle_name VARCHAR(100) NULL,
	ADD COLUMN last_name VARCHAR(100) NULL;

UPDATE users
SET first_name = NULLIF(SUBSTRING_INDEX(TRIM(COALESCE(full_name, '')), ' ', 1), ''),
	last_name = CASE
		WHEN LOCATE(' ', TRIM(COALESCE(full_name, ''))) = 0 THEN ''
		ELSE SUBSTRING_INDEX(TRIM(COALESCE(full_name, '')), ' ', -1)
	END,
	middle_name = NULLIF(
		TRIM(SUBSTRING(
			TRIM(COALESCE(full_name, '')),
			LOCATE(' ', TRIM(COALESCE(full_name, ''))) + 1,
			CHAR_LENGTH(TRIM(COALESCE(full_name, ''))) -
				LOCATE(' ', TRIM(COALESCE(full_name, ''))) -
				CHAR_LENGTH(SUBSTRING_INDEX(TRIM(COALESCE(full_name, '')), ' ', -1))
		)),
		''
	)
WHERE first_name IS NULL OR last_name IS NULL;

UPDATE users
SET full_name = TRIM(CONCAT_WS(' ', NULLIF(TRIM(first_name), ''), NULLIF(TRIM(middle_name), ''), NULLIF(TRIM(last_name), '')));
