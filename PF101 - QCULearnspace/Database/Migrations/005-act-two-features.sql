ALTER TABLE activities
	ADD COLUMN is_active TINYINT(1) NOT NULL DEFAULT 1;

ALTER TABLE learning_materials
	ADD COLUMN is_active TINYINT(1) NOT NULL DEFAULT 1;

ALTER TABLE submissions
	ADD COLUMN is_active TINYINT(1) NOT NULL DEFAULT 1,
	ADD COLUMN is_submitted TINYINT(1) NOT NULL DEFAULT 0,
	ADD COLUMN remarks TEXT NULL;

UPDATE submissions
SET is_submitted = 1
WHERE submitted_at IS NOT NULL
   OR LOWER(COALESCE(status, '')) IN ('submitted', 'graded', 'late');

CREATE TABLE quizzes (
	quiz_id INT NOT NULL AUTO_INCREMENT,
	course_id INT NOT NULL,
	created_by INT NOT NULL,
	title VARCHAR(255) NOT NULL,
	due_at DATETIME NULL,
	is_active TINYINT(1) NOT NULL DEFAULT 1,
	created_at DATETIME NOT NULL DEFAULT CURRENT_TIMESTAMP,
	PRIMARY KEY (quiz_id),
	INDEX IX_quizzes_course_active (course_id, is_active)
);

CREATE TABLE quiz_questions (
	question_id INT NOT NULL AUTO_INCREMENT,
	quiz_id INT NOT NULL,
	question_text TEXT NOT NULL,
	correct_answer TINYINT(1) NOT NULL,
	question_order INT NOT NULL,
	PRIMARY KEY (question_id),
	INDEX IX_quiz_questions_quiz_order (quiz_id, question_order)
);

CREATE TABLE quiz_results (
	result_id INT NOT NULL AUTO_INCREMENT,
	quiz_id INT NOT NULL,
	user_id INT NOT NULL,
	score INT NOT NULL,
	max_score INT NOT NULL,
	submitted_at DATETIME NOT NULL DEFAULT CURRENT_TIMESTAMP,
	is_active TINYINT(1) NOT NULL DEFAULT 1,
	PRIMARY KEY (result_id),
	UNIQUE INDEX UX_quiz_results_quiz_user (quiz_id, user_id),
	INDEX IX_quiz_results_user (user_id, is_active)
);

CREATE TABLE quiz_answers (
	answer_id INT NOT NULL AUTO_INCREMENT,
	result_id INT NOT NULL,
	question_id INT NOT NULL,
	selected_answer TINYINT(1) NOT NULL,
	is_correct TINYINT(1) NOT NULL,
	PRIMARY KEY (answer_id),
	UNIQUE INDEX UX_quiz_answers_result_question (result_id, question_id)
);
