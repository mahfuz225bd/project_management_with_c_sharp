-- Clean-install schema; not a migration.

CREATE DATABASE IF NOT EXISTS project_management
    CHARACTER SET utf8mb4
    COLLATE utf8mb4_unicode_ci;

USE project_management;

-- EMPLOYEES with Username and Password Hash
CREATE TABLE IF NOT EXISTS employees (
    employee_id INT NOT NULL AUTO_INCREMENT,

    first_name VARCHAR(255) NOT NULL,
    last_name VARCHAR(255) NOT NULL,
    email VARCHAR(320) NOT NULL,
    job_title VARCHAR(25) NOT NULL,
    business_phone VARCHAR(15) NULL,
    home_phone VARCHAR(15) NULL,
    mobile_phone VARCHAR(15) NULL,
    address TEXT NULL,
    city VARCHAR(50) NULL,

    `state/province` VARCHAR(50) NULL,
    `zip/postal_code` VARCHAR(10) NULL,
    `country/region` VARCHAR(50) NULL,

    notes TEXT NULL,
    username VARCHAR(255) NOT NULL,
    password_hash LONGTEXT NOT NULL,

    PRIMARY KEY (employee_id),
    CONSTRAINT uq_employees_username UNIQUE (username),
    CONSTRAINT uq_employees_email UNIQUE (email)
) ENGINE=InnoDB DEFAULT CHARSET=utf8mb4 COLLATE=utf8mb4_unicode_ci;

-- PROJECTS
CREATE TABLE IF NOT EXISTS projects (
    project_id INT NOT NULL AUTO_INCREMENT,

    project_name VARCHAR(255) NOT NULL,
    priority INT NULL,
    status INT NULL,

    begin_date DATE NULL,
    end_date DATE NULL,

    budget_in_days DECIMAL(15,2) NULL,
    budget DECIMAL(15,2) NULL,

    notes TEXT NULL,
    employee_id INT NULL,

    PRIMARY KEY (project_id),
    CONSTRAINT fk_projects_employee
        FOREIGN KEY (employee_id) REFERENCES employees(employee_id)
) ENGINE=InnoDB DEFAULT CHARSET=utf8mb4 COLLATE=utf8mb4_unicode_ci;

-- TASKS
CREATE TABLE IF NOT EXISTS tasks (
    task_id INT NOT NULL AUTO_INCREMENT,

    project_id INT NOT NULL,
    title VARCHAR(255) NOT NULL,

    priority INT NULL,
    status INT NULL,

    cost DECIMAL(15,2) NULL,
    cost_in_days DECIMAL(15,2) NULL,

    percentage_of_completion DECIMAL(5,2) NULL,
    -- No FK: assignment target is undefined.
    assigned_to INT NULL,

    description VARCHAR(500) NULL,

    start_date DATE NULL,
    due_date DATE NULL,

    employee_id INT NULL,

    PRIMARY KEY (task_id),
    CONSTRAINT fk_tasks_project
        FOREIGN KEY (project_id) REFERENCES projects(project_id),
    CONSTRAINT fk_tasks_employee
        FOREIGN KEY (employee_id) REFERENCES employees(employee_id)
) ENGINE=InnoDB DEFAULT CHARSET=utf8mb4 COLLATE=utf8mb4_unicode_ci;
