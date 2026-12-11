USE `qculearnspace`;

INSERT INTO `roles` (`role_name`, `description`)
VALUES
  ('admin', 'System administrator'),
  ('instructor', 'Course instructor'),
  ('student', 'Learner account')
ON DUPLICATE KEY UPDATE
  `description` = VALUES(`description`);
