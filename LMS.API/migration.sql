CREATE TABLE IF NOT EXISTS "__EFMigrationsHistory" (
    "MigrationId" character varying(150) NOT NULL,
    "ProductVersion" character varying(32) NOT NULL,
    CONSTRAINT "PK___EFMigrationsHistory" PRIMARY KEY ("MigrationId")
);

START TRANSACTION;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM "__EFMigrationsHistory" WHERE "MigrationId" = '20251102141124_InitialCreate') THEN
    CREATE TYPE news_types AS ENUM ('public', 'teacher');
    CREATE TYPE roles AS ENUM ('admin', 'manager', 'student', 'teacher');
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM "__EFMigrationsHistory" WHERE "MigrationId" = '20251102141124_InitialCreate') THEN
    CREATE TABLE "News" (
        "Id" uuid NOT NULL,
        "Title" character varying(200) NOT NULL,
        "Description" character varying(2000) NOT NULL,
        "Banner" character varying(500),
        "Type" news_types NOT NULL,
        "Created" timestamp with time zone NOT NULL DEFAULT (now()),
        CONSTRAINT "PK_News" PRIMARY KEY ("Id")
    );
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM "__EFMigrationsHistory" WHERE "MigrationId" = '20251102141124_InitialCreate') THEN
    CREATE TABLE "Users" (
        "Id" uuid NOT NULL,
        "Name" character varying(50) NOT NULL,
        "Surname" character varying(50) NOT NULL,
        "Patronymic" character varying(50) NOT NULL,
        "Email" character varying(100) NOT NULL,
        "PhoneNumber" character varying(30),
        "Password" character varying(100) NOT NULL,
        "Role" roles NOT NULL,
        "Disabled" boolean,
        "Created" timestamp with time zone NOT NULL DEFAULT (now()),
        CONSTRAINT "PK_Users" PRIMARY KEY ("Id")
    );
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM "__EFMigrationsHistory" WHERE "MigrationId" = '20251102141124_InitialCreate') THEN
    CREATE TABLE "Admins" (
        "Id" uuid NOT NULL,
        CONSTRAINT "PK_Admins" PRIMARY KEY ("Id"),
        CONSTRAINT "FK_Admins_Users_Id" FOREIGN KEY ("Id") REFERENCES "Users" ("Id") ON DELETE CASCADE
    );
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM "__EFMigrationsHistory" WHERE "MigrationId" = '20251102141124_InitialCreate') THEN
    CREATE TABLE "Managers" (
        "Id" uuid NOT NULL,
        CONSTRAINT "PK_Managers" PRIMARY KEY ("Id"),
        CONSTRAINT "FK_Managers_Users_Id" FOREIGN KEY ("Id") REFERENCES "Users" ("Id") ON DELETE CASCADE
    );
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM "__EFMigrationsHistory" WHERE "MigrationId" = '20251102141124_InitialCreate') THEN
    CREATE TABLE "Session" (
        "Id" uuid NOT NULL,
        "UserId" uuid NOT NULL,
        "AccessTokenId" uuid NOT NULL,
        "RefreshTokenId" uuid NOT NULL,
        "Refreshed" timestamp with time zone,
        "Expires" timestamp with time zone NOT NULL,
        "Created" timestamp with time zone NOT NULL DEFAULT (now()),
        CONSTRAINT "PK_Session" PRIMARY KEY ("Id"),
        CONSTRAINT "FK_Session_Users_UserId" FOREIGN KEY ("UserId") REFERENCES "Users" ("Id") ON DELETE CASCADE
    );
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM "__EFMigrationsHistory" WHERE "MigrationId" = '20251102141124_InitialCreate') THEN
    CREATE TABLE "Teachers" (
        "Id" uuid NOT NULL,
        CONSTRAINT "PK_Teachers" PRIMARY KEY ("Id"),
        CONSTRAINT "FK_Teachers_Users_Id" FOREIGN KEY ("Id") REFERENCES "Users" ("Id") ON DELETE CASCADE
    );
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM "__EFMigrationsHistory" WHERE "MigrationId" = '20251102141124_InitialCreate') THEN
    CREATE TABLE "Groups" (
        "Id" uuid NOT NULL,
        "Name" character varying(100) NOT NULL,
        "TeacherId" uuid,
        CONSTRAINT "PK_Groups" PRIMARY KEY ("Id"),
        CONSTRAINT "FK_Groups_Teachers_TeacherId" FOREIGN KEY ("TeacherId") REFERENCES "Teachers" ("Id") ON DELETE RESTRICT
    );
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM "__EFMigrationsHistory" WHERE "MigrationId" = '20251102141124_InitialCreate') THEN
    CREATE TABLE "Homeworks" (
        "Id" uuid NOT NULL,
        "Title" character varying(200) NOT NULL,
        "Comment" character varying(1000) NOT NULL,
        "GroupId" uuid NOT NULL,
        "Deadline" timestamp with time zone NOT NULL,
        "File" character varying(500) NOT NULL,
        CONSTRAINT "PK_Homeworks" PRIMARY KEY ("Id"),
        CONSTRAINT "FK_Homeworks_Groups_GroupId" FOREIGN KEY ("GroupId") REFERENCES "Groups" ("Id") ON DELETE CASCADE
    );
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM "__EFMigrationsHistory" WHERE "MigrationId" = '20251102141124_InitialCreate') THEN
    CREATE TABLE "Students" (
        "Id" uuid NOT NULL,
        "GroupId" uuid NOT NULL,
        CONSTRAINT "PK_Students" PRIMARY KEY ("Id"),
        CONSTRAINT "FK_Students_Groups_GroupId" FOREIGN KEY ("GroupId") REFERENCES "Groups" ("Id") ON DELETE CASCADE,
        CONSTRAINT "FK_Students_Users_Id" FOREIGN KEY ("Id") REFERENCES "Users" ("Id") ON DELETE CASCADE
    );
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM "__EFMigrationsHistory" WHERE "MigrationId" = '20251102141124_InitialCreate') THEN
    CREATE TABLE "HomeworkSubmissions" (
        "Id" uuid NOT NULL,
        "HomeworkId" uuid NOT NULL,
        "StudentId" uuid NOT NULL,
        "File" character varying(500) NOT NULL,
        "Note" character varying(1000),
        "Point" integer,
        CONSTRAINT "PK_HomeworkSubmissions" PRIMARY KEY ("Id"),
        CONSTRAINT "FK_HomeworkSubmissions_Homeworks_HomeworkId" FOREIGN KEY ("HomeworkId") REFERENCES "Homeworks" ("Id") ON DELETE CASCADE,
        CONSTRAINT "FK_HomeworkSubmissions_Students_StudentId" FOREIGN KEY ("StudentId") REFERENCES "Students" ("Id") ON DELETE RESTRICT
    );
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM "__EFMigrationsHistory" WHERE "MigrationId" = '20251102141124_InitialCreate') THEN
    CREATE INDEX "IX_Groups_TeacherId" ON "Groups" ("TeacherId");
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM "__EFMigrationsHistory" WHERE "MigrationId" = '20251102141124_InitialCreate') THEN
    CREATE INDEX "IX_Homeworks_GroupId" ON "Homeworks" ("GroupId");
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM "__EFMigrationsHistory" WHERE "MigrationId" = '20251102141124_InitialCreate') THEN
    CREATE INDEX "IX_HomeworkSubmissions_HomeworkId" ON "HomeworkSubmissions" ("HomeworkId");
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM "__EFMigrationsHistory" WHERE "MigrationId" = '20251102141124_InitialCreate') THEN
    CREATE INDEX "IX_HomeworkSubmissions_StudentId" ON "HomeworkSubmissions" ("StudentId");
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM "__EFMigrationsHistory" WHERE "MigrationId" = '20251102141124_InitialCreate') THEN
    CREATE INDEX "IX_Session_UserId" ON "Session" ("UserId");
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM "__EFMigrationsHistory" WHERE "MigrationId" = '20251102141124_InitialCreate') THEN
    CREATE INDEX "IX_Students_GroupId" ON "Students" ("GroupId");
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM "__EFMigrationsHistory" WHERE "MigrationId" = '20251102141124_InitialCreate') THEN
    INSERT INTO "__EFMigrationsHistory" ("MigrationId", "ProductVersion")
    VALUES ('20251102141124_InitialCreate', '9.0.10');
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM "__EFMigrationsHistory" WHERE "MigrationId" = '20251109194708_UpdateRoles') THEN
    INSERT INTO "__EFMigrationsHistory" ("MigrationId", "ProductVersion")
    VALUES ('20251109194708_UpdateRoles', '9.0.10');
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM "__EFMigrationsHistory" WHERE "MigrationId" = '20251110052149_UpdateUserEntity') THEN
    ALTER TABLE "Users" DROP COLUMN "Disabled";
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM "__EFMigrationsHistory" WHERE "MigrationId" = '20251110052149_UpdateUserEntity') THEN
    ALTER TABLE "Users" ADD "Disabled" timestamp with time zone;
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM "__EFMigrationsHistory" WHERE "MigrationId" = '20251110052149_UpdateUserEntity') THEN
    INSERT INTO "__EFMigrationsHistory" ("MigrationId", "ProductVersion")
    VALUES ('20251110052149_UpdateUserEntity', '9.0.10');
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM "__EFMigrationsHistory" WHERE "MigrationId" = '20251113061000_UpdateEntities') THEN
    ALTER TABLE "Users" DROP COLUMN "Patronymic";
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM "__EFMigrationsHistory" WHERE "MigrationId" = '20251113061000_UpdateEntities') THEN
    ALTER TABLE "Users" ADD "Patronymic" character varying(50);
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM "__EFMigrationsHistory" WHERE "MigrationId" = '20251113061000_UpdateEntities') THEN
    INSERT INTO "__EFMigrationsHistory" ("MigrationId", "ProductVersion")
    VALUES ('20251113061000_UpdateEntities', '9.0.10');
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM "__EFMigrationsHistory" WHERE "MigrationId" = '20251114105433_RenamePatronymicField') THEN
    INSERT INTO "__EFMigrationsHistory" ("MigrationId", "ProductVersion")
    VALUES ('20251114105433_RenamePatronymicField', '9.0.10');
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM "__EFMigrationsHistory" WHERE "MigrationId" = '20251222190840_UpdateEntities2') THEN
    ALTER TABLE "Admins" DROP CONSTRAINT "FK_Admins_Users_Id";
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM "__EFMigrationsHistory" WHERE "MigrationId" = '20251222190840_UpdateEntities2') THEN
    ALTER TABLE "Groups" DROP CONSTRAINT "FK_Groups_Teachers_TeacherId";
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM "__EFMigrationsHistory" WHERE "MigrationId" = '20251222190840_UpdateEntities2') THEN
    ALTER TABLE "HomeworkSubmissions" DROP CONSTRAINT "FK_HomeworkSubmissions_Students_StudentId";
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM "__EFMigrationsHistory" WHERE "MigrationId" = '20251222190840_UpdateEntities2') THEN
    ALTER TABLE "Managers" DROP CONSTRAINT "FK_Managers_Users_Id";
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM "__EFMigrationsHistory" WHERE "MigrationId" = '20251222190840_UpdateEntities2') THEN
    ALTER TABLE "Session" DROP CONSTRAINT "FK_Session_Users_UserId";
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM "__EFMigrationsHistory" WHERE "MigrationId" = '20251222190840_UpdateEntities2') THEN
    ALTER TABLE "Students" DROP CONSTRAINT "FK_Students_Groups_GroupId";
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM "__EFMigrationsHistory" WHERE "MigrationId" = '20251222190840_UpdateEntities2') THEN
    ALTER TABLE "Students" DROP CONSTRAINT "FK_Students_Users_Id";
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM "__EFMigrationsHistory" WHERE "MigrationId" = '20251222190840_UpdateEntities2') THEN
    ALTER TABLE "Teachers" DROP CONSTRAINT "FK_Teachers_Users_Id";
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM "__EFMigrationsHistory" WHERE "MigrationId" = '20251222190840_UpdateEntities2') THEN
    DROP TABLE "Users";
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM "__EFMigrationsHistory" WHERE "MigrationId" = '20251222190840_UpdateEntities2') THEN
    DROP INDEX "IX_Groups_TeacherId";
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM "__EFMigrationsHistory" WHERE "MigrationId" = '20251222190840_UpdateEntities2') THEN
    ALTER TABLE "Session" DROP CONSTRAINT "PK_Session";
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM "__EFMigrationsHistory" WHERE "MigrationId" = '20251222190840_UpdateEntities2') THEN
    ALTER TABLE "Groups" DROP COLUMN "TeacherId";
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM "__EFMigrationsHistory" WHERE "MigrationId" = '20251222190840_UpdateEntities2') THEN
    ALTER TABLE "Session" RENAME TO "Sessions";
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM "__EFMigrationsHistory" WHERE "MigrationId" = '20251222190840_UpdateEntities2') THEN
    ALTER INDEX "IX_Session_UserId" RENAME TO "IX_Sessions_UserId";
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM "__EFMigrationsHistory" WHERE "MigrationId" = '20251222190840_UpdateEntities2') THEN
    ALTER TABLE "Teachers" ADD "Created" timestamp with time zone NOT NULL DEFAULT TIMESTAMPTZ '-infinity';
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM "__EFMigrationsHistory" WHERE "MigrationId" = '20251222190840_UpdateEntities2') THEN
    ALTER TABLE "Teachers" ADD "Disabled" timestamp with time zone;
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM "__EFMigrationsHistory" WHERE "MigrationId" = '20251222190840_UpdateEntities2') THEN
    ALTER TABLE "Teachers" ADD "Email" text NOT NULL DEFAULT '';
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM "__EFMigrationsHistory" WHERE "MigrationId" = '20251222190840_UpdateEntities2') THEN
    ALTER TABLE "Teachers" ADD "Name" text NOT NULL DEFAULT '';
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM "__EFMigrationsHistory" WHERE "MigrationId" = '20251222190840_UpdateEntities2') THEN
    ALTER TABLE "Teachers" ADD "Password" text NOT NULL DEFAULT '';
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM "__EFMigrationsHistory" WHERE "MigrationId" = '20251222190840_UpdateEntities2') THEN
    ALTER TABLE "Teachers" ADD "Patronymic" text;
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM "__EFMigrationsHistory" WHERE "MigrationId" = '20251222190840_UpdateEntities2') THEN
    ALTER TABLE "Teachers" ADD "PhoneNumber" text;
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM "__EFMigrationsHistory" WHERE "MigrationId" = '20251222190840_UpdateEntities2') THEN
    ALTER TABLE "Teachers" ADD "Role" roles NOT NULL DEFAULT 'admin'::roles;
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM "__EFMigrationsHistory" WHERE "MigrationId" = '20251222190840_UpdateEntities2') THEN
    ALTER TABLE "Teachers" ADD "Surname" text NOT NULL DEFAULT '';
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM "__EFMigrationsHistory" WHERE "MigrationId" = '20251222190840_UpdateEntities2') THEN
    ALTER TABLE "Students" ADD "Created" timestamp with time zone NOT NULL DEFAULT TIMESTAMPTZ '-infinity';
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM "__EFMigrationsHistory" WHERE "MigrationId" = '20251222190840_UpdateEntities2') THEN
    ALTER TABLE "Students" ADD "Disabled" timestamp with time zone;
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM "__EFMigrationsHistory" WHERE "MigrationId" = '20251222190840_UpdateEntities2') THEN
    ALTER TABLE "Students" ADD "Email" text NOT NULL DEFAULT '';
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM "__EFMigrationsHistory" WHERE "MigrationId" = '20251222190840_UpdateEntities2') THEN
    ALTER TABLE "Students" ADD "Name" text NOT NULL DEFAULT '';
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM "__EFMigrationsHistory" WHERE "MigrationId" = '20251222190840_UpdateEntities2') THEN
    ALTER TABLE "Students" ADD "Password" text NOT NULL DEFAULT '';
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM "__EFMigrationsHistory" WHERE "MigrationId" = '20251222190840_UpdateEntities2') THEN
    ALTER TABLE "Students" ADD "Patronymic" text;
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM "__EFMigrationsHistory" WHERE "MigrationId" = '20251222190840_UpdateEntities2') THEN
    ALTER TABLE "Students" ADD "PhoneNumber" text;
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM "__EFMigrationsHistory" WHERE "MigrationId" = '20251222190840_UpdateEntities2') THEN
    ALTER TABLE "Students" ADD "Role" roles NOT NULL DEFAULT 'admin'::roles;
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM "__EFMigrationsHistory" WHERE "MigrationId" = '20251222190840_UpdateEntities2') THEN
    ALTER TABLE "Students" ADD "Surname" text NOT NULL DEFAULT '';
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM "__EFMigrationsHistory" WHERE "MigrationId" = '20251222190840_UpdateEntities2') THEN
    ALTER TABLE "News" ALTER COLUMN "Title" TYPE text;
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM "__EFMigrationsHistory" WHERE "MigrationId" = '20251222190840_UpdateEntities2') THEN
    ALTER TABLE "News" ALTER COLUMN "Description" TYPE text;
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM "__EFMigrationsHistory" WHERE "MigrationId" = '20251222190840_UpdateEntities2') THEN
    ALTER TABLE "News" ALTER COLUMN "Created" DROP DEFAULT;
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM "__EFMigrationsHistory" WHERE "MigrationId" = '20251222190840_UpdateEntities2') THEN
    ALTER TABLE "News" ALTER COLUMN "Banner" TYPE text;
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM "__EFMigrationsHistory" WHERE "MigrationId" = '20251222190840_UpdateEntities2') THEN
    ALTER TABLE "Managers" ADD "Created" timestamp with time zone NOT NULL DEFAULT TIMESTAMPTZ '-infinity';
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM "__EFMigrationsHistory" WHERE "MigrationId" = '20251222190840_UpdateEntities2') THEN
    ALTER TABLE "Managers" ADD "Disabled" timestamp with time zone;
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM "__EFMigrationsHistory" WHERE "MigrationId" = '20251222190840_UpdateEntities2') THEN
    ALTER TABLE "Managers" ADD "Email" text NOT NULL DEFAULT '';
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM "__EFMigrationsHistory" WHERE "MigrationId" = '20251222190840_UpdateEntities2') THEN
    ALTER TABLE "Managers" ADD "Name" text NOT NULL DEFAULT '';
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM "__EFMigrationsHistory" WHERE "MigrationId" = '20251222190840_UpdateEntities2') THEN
    ALTER TABLE "Managers" ADD "Password" text NOT NULL DEFAULT '';
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM "__EFMigrationsHistory" WHERE "MigrationId" = '20251222190840_UpdateEntities2') THEN
    ALTER TABLE "Managers" ADD "Patronymic" text;
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM "__EFMigrationsHistory" WHERE "MigrationId" = '20251222190840_UpdateEntities2') THEN
    ALTER TABLE "Managers" ADD "PhoneNumber" text;
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM "__EFMigrationsHistory" WHERE "MigrationId" = '20251222190840_UpdateEntities2') THEN
    ALTER TABLE "Managers" ADD "Role" roles NOT NULL DEFAULT 'admin'::roles;
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM "__EFMigrationsHistory" WHERE "MigrationId" = '20251222190840_UpdateEntities2') THEN
    ALTER TABLE "Managers" ADD "Surname" text NOT NULL DEFAULT '';
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM "__EFMigrationsHistory" WHERE "MigrationId" = '20251222190840_UpdateEntities2') THEN
    ALTER TABLE "HomeworkSubmissions" ALTER COLUMN "Note" TYPE text;
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM "__EFMigrationsHistory" WHERE "MigrationId" = '20251222190840_UpdateEntities2') THEN
    ALTER TABLE "HomeworkSubmissions" ALTER COLUMN "File" TYPE text;
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM "__EFMigrationsHistory" WHERE "MigrationId" = '20251222190840_UpdateEntities2') THEN
    ALTER TABLE "Homeworks" ALTER COLUMN "Title" TYPE text;
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM "__EFMigrationsHistory" WHERE "MigrationId" = '20251222190840_UpdateEntities2') THEN
    ALTER TABLE "Homeworks" ALTER COLUMN "File" TYPE text;
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM "__EFMigrationsHistory" WHERE "MigrationId" = '20251222190840_UpdateEntities2') THEN
    ALTER TABLE "Homeworks" ALTER COLUMN "Comment" TYPE text;
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM "__EFMigrationsHistory" WHERE "MigrationId" = '20251222190840_UpdateEntities2') THEN
    ALTER TABLE "Groups" ALTER COLUMN "Name" TYPE text;
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM "__EFMigrationsHistory" WHERE "MigrationId" = '20251222190840_UpdateEntities2') THEN
    ALTER TABLE "Admins" ADD "Created" timestamp with time zone NOT NULL DEFAULT TIMESTAMPTZ '-infinity';
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM "__EFMigrationsHistory" WHERE "MigrationId" = '20251222190840_UpdateEntities2') THEN
    ALTER TABLE "Admins" ADD "Disabled" timestamp with time zone;
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM "__EFMigrationsHistory" WHERE "MigrationId" = '20251222190840_UpdateEntities2') THEN
    ALTER TABLE "Admins" ADD "Email" text NOT NULL DEFAULT '';
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM "__EFMigrationsHistory" WHERE "MigrationId" = '20251222190840_UpdateEntities2') THEN
    ALTER TABLE "Admins" ADD "Name" text NOT NULL DEFAULT '';
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM "__EFMigrationsHistory" WHERE "MigrationId" = '20251222190840_UpdateEntities2') THEN
    ALTER TABLE "Admins" ADD "Password" text NOT NULL DEFAULT '';
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM "__EFMigrationsHistory" WHERE "MigrationId" = '20251222190840_UpdateEntities2') THEN
    ALTER TABLE "Admins" ADD "Patronymic" text;
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM "__EFMigrationsHistory" WHERE "MigrationId" = '20251222190840_UpdateEntities2') THEN
    ALTER TABLE "Admins" ADD "PhoneNumber" text;
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM "__EFMigrationsHistory" WHERE "MigrationId" = '20251222190840_UpdateEntities2') THEN
    ALTER TABLE "Admins" ADD "Role" roles NOT NULL DEFAULT 'admin'::roles;
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM "__EFMigrationsHistory" WHERE "MigrationId" = '20251222190840_UpdateEntities2') THEN
    ALTER TABLE "Admins" ADD "Surname" text NOT NULL DEFAULT '';
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM "__EFMigrationsHistory" WHERE "MigrationId" = '20251222190840_UpdateEntities2') THEN
    ALTER TABLE "Sessions" ALTER COLUMN "Created" DROP DEFAULT;
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM "__EFMigrationsHistory" WHERE "MigrationId" = '20251222190840_UpdateEntities2') THEN
    ALTER TABLE "Sessions" ADD "UserId1" uuid NOT NULL DEFAULT '00000000-0000-0000-0000-000000000000';
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM "__EFMigrationsHistory" WHERE "MigrationId" = '20251222190840_UpdateEntities2') THEN
    ALTER TABLE "Sessions" ADD CONSTRAINT "PK_Sessions" PRIMARY KEY ("Id");
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM "__EFMigrationsHistory" WHERE "MigrationId" = '20251222190840_UpdateEntities2') THEN
    CREATE TABLE "TeacherGroups" (
        "TeacherId" uuid NOT NULL,
        "GroupId" uuid NOT NULL,
        CONSTRAINT "PK_TeacherGroups" PRIMARY KEY ("TeacherId", "GroupId"),
        CONSTRAINT "FK_TeacherGroups_Groups_GroupId" FOREIGN KEY ("GroupId") REFERENCES "Groups" ("Id") ON DELETE CASCADE,
        CONSTRAINT "FK_TeacherGroups_Teachers_TeacherId" FOREIGN KEY ("TeacherId") REFERENCES "Teachers" ("Id") ON DELETE CASCADE
    );
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM "__EFMigrationsHistory" WHERE "MigrationId" = '20251222190840_UpdateEntities2') THEN
    CREATE UNIQUE INDEX "IX_Teachers_Email" ON "Teachers" ("Email");
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM "__EFMigrationsHistory" WHERE "MigrationId" = '20251222190840_UpdateEntities2') THEN
    CREATE UNIQUE INDEX "IX_Students_Email" ON "Students" ("Email");
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM "__EFMigrationsHistory" WHERE "MigrationId" = '20251222190840_UpdateEntities2') THEN
    CREATE UNIQUE INDEX "IX_Managers_Email" ON "Managers" ("Email");
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM "__EFMigrationsHistory" WHERE "MigrationId" = '20251222190840_UpdateEntities2') THEN
    CREATE UNIQUE INDEX "IX_Admins_Email" ON "Admins" ("Email");
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM "__EFMigrationsHistory" WHERE "MigrationId" = '20251222190840_UpdateEntities2') THEN
    CREATE INDEX "IX_Sessions_Expires" ON "Sessions" ("Expires");
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM "__EFMigrationsHistory" WHERE "MigrationId" = '20251222190840_UpdateEntities2') THEN
    CREATE INDEX "IX_Sessions_UserId1" ON "Sessions" ("UserId1");
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM "__EFMigrationsHistory" WHERE "MigrationId" = '20251222190840_UpdateEntities2') THEN
    CREATE INDEX "IX_TeacherGroups_GroupId" ON "TeacherGroups" ("GroupId");
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM "__EFMigrationsHistory" WHERE "MigrationId" = '20251222190840_UpdateEntities2') THEN
    ALTER TABLE "HomeworkSubmissions" ADD CONSTRAINT "FK_HomeworkSubmissions_Students_StudentId" FOREIGN KEY ("StudentId") REFERENCES "Students" ("Id") ON DELETE CASCADE;
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM "__EFMigrationsHistory" WHERE "MigrationId" = '20251222190840_UpdateEntities2') THEN
    ALTER TABLE "Students" ADD CONSTRAINT "FK_Students_Groups_GroupId" FOREIGN KEY ("GroupId") REFERENCES "Groups" ("Id") ON DELETE RESTRICT;
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM "__EFMigrationsHistory" WHERE "MigrationId" = '20251222190840_UpdateEntities2') THEN
    INSERT INTO "__EFMigrationsHistory" ("MigrationId", "ProductVersion")
    VALUES ('20251222190840_UpdateEntities2', '9.0.10');
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM "__EFMigrationsHistory" WHERE "MigrationId" = '20251224105056_FixSessionAndGroups') THEN
    ALTER TABLE "HomeworkSubmissions" ADD "Created" timestamp with time zone NOT NULL DEFAULT TIMESTAMPTZ '-infinity';
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM "__EFMigrationsHistory" WHERE "MigrationId" = '20251224105056_FixSessionAndGroups') THEN
    ALTER TABLE "Homeworks" ADD "Created" timestamp with time zone NOT NULL DEFAULT TIMESTAMPTZ '-infinity';
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM "__EFMigrationsHistory" WHERE "MigrationId" = '20251224105056_FixSessionAndGroups') THEN
    ALTER TABLE "Groups" ADD "Created" timestamp with time zone NOT NULL DEFAULT TIMESTAMPTZ '-infinity';
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM "__EFMigrationsHistory" WHERE "MigrationId" = '20251224105056_FixSessionAndGroups') THEN
    INSERT INTO "__EFMigrationsHistory" ("MigrationId", "ProductVersion")
    VALUES ('20251224105056_FixSessionAndGroups', '9.0.10');
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM "__EFMigrationsHistory" WHERE "MigrationId" = '20251225071548_AddGroupScheduleAndLesson') THEN
    CREATE TABLE "GroupScheduleRules" (
        "Id" uuid NOT NULL,
        "GroupId" uuid NOT NULL,
        "DayOfWeek" integer NOT NULL,
        "StartTime" interval NOT NULL,
        "Duration" interval NOT NULL,
        "RoomId" uuid NOT NULL,
        "MainTeacherId" uuid NOT NULL,
        "ValidFrom" date NOT NULL,
        "ValidTo" date,
        "Created" timestamp with time zone NOT NULL,
        CONSTRAINT "PK_GroupScheduleRules" PRIMARY KEY ("Id"),
        CONSTRAINT "FK_GroupScheduleRules_Groups_GroupId" FOREIGN KEY ("GroupId") REFERENCES "Groups" ("Id") ON DELETE CASCADE,
        CONSTRAINT "FK_GroupScheduleRules_Teachers_MainTeacherId" FOREIGN KEY ("MainTeacherId") REFERENCES "Teachers" ("Id") ON DELETE RESTRICT
    );
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM "__EFMigrationsHistory" WHERE "MigrationId" = '20251225071548_AddGroupScheduleAndLesson') THEN
    CREATE TABLE "Lessons" (
        "Id" uuid NOT NULL,
        "GroupId" uuid NOT NULL,
        "Date" date NOT NULL,
        "StartTime" interval NOT NULL,
        "Duration" interval NOT NULL,
        "RoomId" uuid NOT NULL,
        "MainTeacherId" uuid NOT NULL,
        "SubstituteTeacherId" uuid,
        "ScheduleRuleId" uuid,
        "IsCancelled" boolean NOT NULL,
        "Note" text,
        "Created" timestamp with time zone NOT NULL,
        CONSTRAINT "PK_Lessons" PRIMARY KEY ("Id"),
        CONSTRAINT "FK_Lessons_GroupScheduleRules_ScheduleRuleId" FOREIGN KEY ("ScheduleRuleId") REFERENCES "GroupScheduleRules" ("Id") ON DELETE SET NULL,
        CONSTRAINT "FK_Lessons_Groups_GroupId" FOREIGN KEY ("GroupId") REFERENCES "Groups" ("Id") ON DELETE CASCADE,
        CONSTRAINT "FK_Lessons_Teachers_MainTeacherId" FOREIGN KEY ("MainTeacherId") REFERENCES "Teachers" ("Id") ON DELETE RESTRICT,
        CONSTRAINT "FK_Lessons_Teachers_SubstituteTeacherId" FOREIGN KEY ("SubstituteTeacherId") REFERENCES "Teachers" ("Id") ON DELETE RESTRICT
    );
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM "__EFMigrationsHistory" WHERE "MigrationId" = '20251225071548_AddGroupScheduleAndLesson') THEN
    CREATE INDEX "IX_GroupScheduleRules_GroupId_DayOfWeek" ON "GroupScheduleRules" ("GroupId", "DayOfWeek");
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM "__EFMigrationsHistory" WHERE "MigrationId" = '20251225071548_AddGroupScheduleAndLesson') THEN
    CREATE INDEX "IX_GroupScheduleRules_MainTeacherId_DayOfWeek" ON "GroupScheduleRules" ("MainTeacherId", "DayOfWeek");
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM "__EFMigrationsHistory" WHERE "MigrationId" = '20251225071548_AddGroupScheduleAndLesson') THEN
    CREATE INDEX "IX_GroupScheduleRules_RoomId_DayOfWeek" ON "GroupScheduleRules" ("RoomId", "DayOfWeek");
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM "__EFMigrationsHistory" WHERE "MigrationId" = '20251225071548_AddGroupScheduleAndLesson') THEN
    CREATE INDEX "IX_GroupScheduleRules_ValidFrom_ValidTo" ON "GroupScheduleRules" ("ValidFrom", "ValidTo");
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM "__EFMigrationsHistory" WHERE "MigrationId" = '20251225071548_AddGroupScheduleAndLesson') THEN
    CREATE INDEX "IX_Lessons_Date_GroupId" ON "Lessons" ("Date", "GroupId");
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM "__EFMigrationsHistory" WHERE "MigrationId" = '20251225071548_AddGroupScheduleAndLesson') THEN
    CREATE INDEX "IX_Lessons_Date_MainTeacherId" ON "Lessons" ("Date", "MainTeacherId");
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM "__EFMigrationsHistory" WHERE "MigrationId" = '20251225071548_AddGroupScheduleAndLesson') THEN
    CREATE INDEX "IX_Lessons_Date_RoomId" ON "Lessons" ("Date", "RoomId");
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM "__EFMigrationsHistory" WHERE "MigrationId" = '20251225071548_AddGroupScheduleAndLesson') THEN
    CREATE INDEX "IX_Lessons_Date_SubstituteTeacherId" ON "Lessons" ("Date", "SubstituteTeacherId");
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM "__EFMigrationsHistory" WHERE "MigrationId" = '20251225071548_AddGroupScheduleAndLesson') THEN
    CREATE INDEX "IX_Lessons_GroupId" ON "Lessons" ("GroupId");
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM "__EFMigrationsHistory" WHERE "MigrationId" = '20251225071548_AddGroupScheduleAndLesson') THEN
    CREATE INDEX "IX_Lessons_MainTeacherId" ON "Lessons" ("MainTeacherId");
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM "__EFMigrationsHistory" WHERE "MigrationId" = '20251225071548_AddGroupScheduleAndLesson') THEN
    CREATE INDEX "IX_Lessons_ScheduleRuleId" ON "Lessons" ("ScheduleRuleId");
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM "__EFMigrationsHistory" WHERE "MigrationId" = '20251225071548_AddGroupScheduleAndLesson') THEN
    CREATE INDEX "IX_Lessons_SubstituteTeacherId" ON "Lessons" ("SubstituteTeacherId");
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM "__EFMigrationsHistory" WHERE "MigrationId" = '20251225071548_AddGroupScheduleAndLesson') THEN
    INSERT INTO "__EFMigrationsHistory" ("MigrationId", "ProductVersion")
    VALUES ('20251225071548_AddGroupScheduleAndLesson', '9.0.10');
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM "__EFMigrationsHistory" WHERE "MigrationId" = '20251228135024_FixSessionAndScheduleModel') THEN
    DROP INDEX "IX_Sessions_UserId1";
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM "__EFMigrationsHistory" WHERE "MigrationId" = '20251228135024_FixSessionAndScheduleModel') THEN
    ALTER TABLE "Sessions" DROP COLUMN "UserId1";
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM "__EFMigrationsHistory" WHERE "MigrationId" = '20251228135024_FixSessionAndScheduleModel') THEN
    ALTER TABLE "Groups" ALTER COLUMN "Name" TYPE character varying(200);
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM "__EFMigrationsHistory" WHERE "MigrationId" = '20251228135024_FixSessionAndScheduleModel') THEN
    INSERT INTO "__EFMigrationsHistory" ("MigrationId", "ProductVersion")
    VALUES ('20251228135024_FixSessionAndScheduleModel', '9.0.10');
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM "__EFMigrationsHistory" WHERE "MigrationId" = '20251228171353_ChangeRoomIdToInt') THEN
    ALTER TABLE "Lessons" DROP COLUMN "RoomId";
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM "__EFMigrationsHistory" WHERE "MigrationId" = '20251228171353_ChangeRoomIdToInt') THEN
    ALTER TABLE "GroupScheduleRules" DROP COLUMN "RoomId";
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM "__EFMigrationsHistory" WHERE "MigrationId" = '20251228171353_ChangeRoomIdToInt') THEN
    CREATE TABLE "Rooms" (
        "Id" integer GENERATED BY DEFAULT AS IDENTITY,
        "Name" character varying(100) NOT NULL,
        "IsAvailable" boolean NOT NULL,
        "Created" timestamp with time zone NOT NULL,
        CONSTRAINT "PK_Rooms" PRIMARY KEY ("Id")
    );
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM "__EFMigrationsHistory" WHERE "MigrationId" = '20251228171353_ChangeRoomIdToInt') THEN
    ALTER TABLE "Lessons" ADD "RoomId" integer NOT NULL DEFAULT 0;
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM "__EFMigrationsHistory" WHERE "MigrationId" = '20251228171353_ChangeRoomIdToInt') THEN
    ALTER TABLE "GroupScheduleRules" ADD "RoomId" integer NOT NULL DEFAULT 0;
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM "__EFMigrationsHistory" WHERE "MigrationId" = '20251228171353_ChangeRoomIdToInt') THEN
    CREATE INDEX "IX_Lessons_RoomId" ON "Lessons" ("RoomId");
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM "__EFMigrationsHistory" WHERE "MigrationId" = '20251228171353_ChangeRoomIdToInt') THEN
    ALTER TABLE "GroupScheduleRules" ADD CONSTRAINT "FK_GroupScheduleRules_Rooms_RoomId" FOREIGN KEY ("RoomId") REFERENCES "Rooms" ("Id") ON DELETE RESTRICT;
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM "__EFMigrationsHistory" WHERE "MigrationId" = '20251228171353_ChangeRoomIdToInt') THEN
    ALTER TABLE "Lessons" ADD CONSTRAINT "FK_Lessons_Rooms_RoomId" FOREIGN KEY ("RoomId") REFERENCES "Rooms" ("Id") ON DELETE RESTRICT;
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM "__EFMigrationsHistory" WHERE "MigrationId" = '20251228171353_ChangeRoomIdToInt') THEN
    INSERT INTO "__EFMigrationsHistory" ("MigrationId", "ProductVersion")
    VALUES ('20251228171353_ChangeRoomIdToInt', '9.0.10');
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM "__EFMigrationsHistory" WHERE "MigrationId" = '20260121095934_MakeValidToRequired') THEN
    UPDATE "GroupScheduleRules" SET "ValidTo" = DATE '-infinity' WHERE "ValidTo" IS NULL;
    ALTER TABLE "GroupScheduleRules" ALTER COLUMN "ValidTo" SET NOT NULL;
    ALTER TABLE "GroupScheduleRules" ALTER COLUMN "ValidTo" SET DEFAULT DATE '-infinity';
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM "__EFMigrationsHistory" WHERE "MigrationId" = '20260121095934_MakeValidToRequired') THEN
    INSERT INTO "__EFMigrationsHistory" ("MigrationId", "ProductVersion")
    VALUES ('20260121095934_MakeValidToRequired', '9.0.10');
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM "__EFMigrationsHistory" WHERE "MigrationId" = '20260121193716_UpdateHomeworkEntity') THEN
    ALTER TABLE "HomeworkSubmissions" ADD "GradedAt" timestamp with time zone;
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM "__EFMigrationsHistory" WHERE "MigrationId" = '20260121193716_UpdateHomeworkEntity') THEN
    ALTER TABLE "HomeworkSubmissions" ADD "GradedByTeacherId" uuid;
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM "__EFMigrationsHistory" WHERE "MigrationId" = '20260121193716_UpdateHomeworkEntity') THEN
    ALTER TABLE "HomeworkSubmissions" ADD "Modified" timestamp with time zone;
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM "__EFMigrationsHistory" WHERE "MigrationId" = '20260121193716_UpdateHomeworkEntity') THEN
    ALTER TABLE "HomeworkSubmissions" ADD "RejectedAt" timestamp with time zone;
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM "__EFMigrationsHistory" WHERE "MigrationId" = '20260121193716_UpdateHomeworkEntity') THEN
    ALTER TABLE "HomeworkSubmissions" ADD "RejectionReason" text;
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM "__EFMigrationsHistory" WHERE "MigrationId" = '20260121193716_UpdateHomeworkEntity') THEN
    ALTER TABLE "HomeworkSubmissions" ADD "Status" integer NOT NULL DEFAULT 0;
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM "__EFMigrationsHistory" WHERE "MigrationId" = '20260121193716_UpdateHomeworkEntity') THEN
    ALTER TABLE "HomeworkSubmissions" ADD "TeacherNote" text;
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM "__EFMigrationsHistory" WHERE "MigrationId" = '20260121193716_UpdateHomeworkEntity') THEN
    ALTER TABLE "Homeworks" ALTER COLUMN "Comment" DROP NOT NULL;
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM "__EFMigrationsHistory" WHERE "MigrationId" = '20260121193716_UpdateHomeworkEntity') THEN
    ALTER TABLE "Homeworks" ADD "CreatedByTeacherId" uuid NOT NULL DEFAULT '00000000-0000-0000-0000-000000000000';
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM "__EFMigrationsHistory" WHERE "MigrationId" = '20260121193716_UpdateHomeworkEntity') THEN
    ALTER TABLE "Homeworks" ADD "LessonId" uuid;
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM "__EFMigrationsHistory" WHERE "MigrationId" = '20260121193716_UpdateHomeworkEntity') THEN
    ALTER TABLE "Homeworks" ADD "Modified" timestamp with time zone NOT NULL DEFAULT TIMESTAMPTZ '-infinity';
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM "__EFMigrationsHistory" WHERE "MigrationId" = '20260121193716_UpdateHomeworkEntity') THEN
    CREATE INDEX "IX_HomeworkSubmissions_GradedByTeacherId" ON "HomeworkSubmissions" ("GradedByTeacherId");
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM "__EFMigrationsHistory" WHERE "MigrationId" = '20260121193716_UpdateHomeworkEntity') THEN
    CREATE INDEX "IX_Homeworks_CreatedByTeacherId" ON "Homeworks" ("CreatedByTeacherId");
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM "__EFMigrationsHistory" WHERE "MigrationId" = '20260121193716_UpdateHomeworkEntity') THEN
    CREATE INDEX "IX_Homeworks_LessonId" ON "Homeworks" ("LessonId");
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM "__EFMigrationsHistory" WHERE "MigrationId" = '20260121193716_UpdateHomeworkEntity') THEN
    ALTER TABLE "Homeworks" ADD CONSTRAINT "FK_Homeworks_Lessons_LessonId" FOREIGN KEY ("LessonId") REFERENCES "Lessons" ("Id");
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM "__EFMigrationsHistory" WHERE "MigrationId" = '20260121193716_UpdateHomeworkEntity') THEN
    ALTER TABLE "Homeworks" ADD CONSTRAINT "FK_Homeworks_Teachers_CreatedByTeacherId" FOREIGN KEY ("CreatedByTeacherId") REFERENCES "Teachers" ("Id") ON DELETE CASCADE;
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM "__EFMigrationsHistory" WHERE "MigrationId" = '20260121193716_UpdateHomeworkEntity') THEN
    ALTER TABLE "HomeworkSubmissions" ADD CONSTRAINT "FK_HomeworkSubmissions_Teachers_GradedByTeacherId" FOREIGN KEY ("GradedByTeacherId") REFERENCES "Teachers" ("Id");
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM "__EFMigrationsHistory" WHERE "MigrationId" = '20260121193716_UpdateHomeworkEntity') THEN
    INSERT INTO "__EFMigrationsHistory" ("MigrationId", "ProductVersion")
    VALUES ('20260121193716_UpdateHomeworkEntity', '9.0.10');
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM "__EFMigrationsHistory" WHERE "MigrationId" = '20260128093119_AddPhotoUrlToUser') THEN
    ALTER TABLE "Teachers" ADD "PhotoUrl" text;
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM "__EFMigrationsHistory" WHERE "MigrationId" = '20260128093119_AddPhotoUrlToUser') THEN
    ALTER TABLE "Students" ADD "PhotoUrl" text;
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM "__EFMigrationsHistory" WHERE "MigrationId" = '20260128093119_AddPhotoUrlToUser') THEN
    ALTER TABLE "Managers" ADD "PhotoUrl" text;
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM "__EFMigrationsHistory" WHERE "MigrationId" = '20260128093119_AddPhotoUrlToUser') THEN
    ALTER TABLE "Admins" ADD "PhotoUrl" text;
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM "__EFMigrationsHistory" WHERE "MigrationId" = '20260128093119_AddPhotoUrlToUser') THEN
    INSERT INTO "__EFMigrationsHistory" ("MigrationId", "ProductVersion")
    VALUES ('20260128093119_AddPhotoUrlToUser', '9.0.10');
    END IF;
END $EF$;
COMMIT;

