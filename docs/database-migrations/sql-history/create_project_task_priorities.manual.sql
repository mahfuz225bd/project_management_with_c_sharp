-- Additive, manual setup for database-backed priority labels.
-- Review and back up the target database before applying. This script does not alter projects/tasks.
CREATE TABLE IF NOT EXISTS project_task_priorities (
    priority_id TINYINT UNSIGNED NOT NULL,
    priority_name VARCHAR(50) NOT NULL,
    is_active BOOLEAN NOT NULL DEFAULT TRUE,
    created_at TIMESTAMP NOT NULL DEFAULT CURRENT_TIMESTAMP,
    updated_at TIMESTAMP NOT NULL DEFAULT CURRENT_TIMESTAMP ON UPDATE CURRENT_TIMESTAMP,
    PRIMARY KEY (priority_id),
    UNIQUE KEY uq_project_task_priorities_name (priority_name),
    CONSTRAINT chk_project_task_priorities_stable_ids CHECK (priority_id IN (1, 2, 3))
);

INSERT IGNORE INTO project_task_priorities (priority_id, priority_name, is_active) VALUES
    (1, 'Low', TRUE),
    (2, 'Medium', TRUE),
    (3, 'High', TRUE);
