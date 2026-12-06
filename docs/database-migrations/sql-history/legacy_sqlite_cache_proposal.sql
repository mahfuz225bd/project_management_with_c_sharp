-- PROPOSAL ONLY: local cache and pending profile changes.

PRAGMA foreign_keys = ON;

-- Cache for employee data
CREATE TABLE IF NOT EXISTS employees_cache (
    employee_id INTEGER PRIMARY KEY,

    first_name VARCHAR(255) NOT NULL,
    last_name VARCHAR(255) NOT NULL,
    email VARCHAR(320) NOT NULL,
    job_title VARCHAR(25) NOT NULL,
    business_phone VARCHAR(15) NULL,
    home_phone VARCHAR(15) NULL,
    mobile_phone VARCHAR(15) NULL,
    address TEXT NULL,
    city VARCHAR(50) NULL,

    "state/province" VARCHAR(50) NULL,
    "zip/postal_code" VARCHAR(10) NULL,
    "country/region" VARCHAR(50) NULL,

    notes TEXT NULL,
    username VARCHAR(255) NOT NULL,

    -- NULL until the server supplies a version.
    profile_version INTEGER NULL,
    cached_at TEXT NOT NULL,

    CONSTRAINT uq_employees_username UNIQUE (username),
    CONSTRAINT uq_employees_email UNIQUE (email)
);

-- Cache for project data
CREATE TABLE IF NOT EXISTS projects_cache (
    project_id INTEGER PRIMARY KEY,

    project_name VARCHAR(255) NOT NULL,
    priority INTEGER NULL,
    status INTEGER NULL,

    begin_date DATE NULL,
    end_date DATE NULL,

    budget_in_days DECIMAL(15,2) NULL,
    budget DECIMAL(15,2) NULL,

    notes TEXT NULL,
    employee_id INTEGER NULL,

    cached_at TEXT NOT NULL
);

-- Cache for task data
CREATE TABLE IF NOT EXISTS tasks_cache (
    task_id INTEGER PRIMARY KEY,

    project_id INTEGER NOT NULL,
    title VARCHAR(255) NOT NULL,

    priority INTEGER NULL,
    status INTEGER NULL,

    cost DECIMAL(15,2) NULL,
    cost_in_days DECIMAL(15,2) NULL,

    percentage_of_completion DECIMAL(5,2) NULL,

    assigned_to INTEGER NULL,

    description VARCHAR(500) NULL,

    start_date DATE NULL,
    due_date DATE NULL,

    employee_id INTEGER NULL,

    cached_at TEXT NOT NULL
);
CREATE TABLE IF NOT EXISTS pending_profile_changes (
    operation_id TEXT PRIMARY KEY NOT NULL,
    employee_id INTEGER NOT NULL,
    base_version INTEGER NOT NULL,
    changed_fields_json TEXT NOT NULL,
    client_created_at TEXT NOT NULL,
    sync_status TEXT NOT NULL DEFAULT 'pending'
        CHECK (sync_status IN (
            'pending',
            'processing',
            'conflict',
            'failed',
            'acknowledged'
        )),
    attempt_count INTEGER NOT NULL DEFAULT 0 CHECK (attempt_count >= 0),
    last_error TEXT NULL
);

CREATE TABLE IF NOT EXISTS cache_metadata (
    key TEXT PRIMARY KEY NOT NULL,
    value TEXT NOT NULL
);

-- Use the authenticated API identity; do not authorize from this local ID.
-- Never cache credentials or password hashes.