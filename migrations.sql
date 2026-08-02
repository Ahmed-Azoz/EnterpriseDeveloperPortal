IF OBJECT_ID(N'[__EFMigrationsHistory]') IS NULL
BEGIN
    CREATE TABLE [__EFMigrationsHistory] (
        [MigrationId] nvarchar(150) NOT NULL,
        [ProductVersion] nvarchar(32) NOT NULL,
        CONSTRAINT [PK___EFMigrationsHistory] PRIMARY KEY ([MigrationId])
    );
END;
GO

BEGIN TRANSACTION;
IF SCHEMA_ID(N'prj') IS NULL EXEC(N'CREATE SCHEMA [prj];');

CREATE TABLE [prj].[Categories] (
    [Id] uniqueidentifier NOT NULL,
    [Name] nvarchar(200) NOT NULL,
    [Description] nvarchar(1000) NULL,
    [CreationTime] datetime2 NOT NULL,
    [LastModificationTime] datetime2 NULL,
    [CreatedBy] nvarchar(256) NULL,
    [LastModifiedBy] nvarchar(256) NULL,
    [IsDeleted] bit NOT NULL,
    [RowVersion] rowversion NULL,
    CONSTRAINT [PK_Categories] PRIMARY KEY ([Id])
);

CREATE INDEX [IX_Categories_Name] ON [prj].[Categories] ([Name]);

CREATE TABLE [prj].[Projects] (
    [Id] uniqueidentifier NOT NULL,
    [Name] nvarchar(200) NOT NULL,
    [Description] nvarchar(2000) NULL,
    [CategoryId] uniqueidentifier NOT NULL,
    [CreationTime] datetime2 NOT NULL,
    [LastModificationTime] datetime2 NULL,
    [CreatedBy] nvarchar(256) NULL,
    [LastModifiedBy] nvarchar(256) NULL,
    [IsDeleted] bit NOT NULL,
    [RowVersion] rowversion NULL,
    CONSTRAINT [PK_Projects] PRIMARY KEY ([Id]),
    CONSTRAINT [FK_Projects_Categories_CategoryId] FOREIGN KEY ([CategoryId]) REFERENCES [prj].[Categories] ([Id]) ON DELETE NO ACTION
);

CREATE INDEX [IX_Projects_Name] ON [prj].[Projects] ([Name]);

CREATE INDEX [IX_Projects_CategoryId] ON [prj].[Projects] ([CategoryId]);

CREATE TABLE [prj].[ProjectIntegrations] (
    [Id] uniqueidentifier NOT NULL,
    [ProjectId] uniqueidentifier NOT NULL,
    [IntegrationType] nvarchar(200) NOT NULL,
    [ConfigurationJson] nvarchar(max) NULL,
    [CreationTime] datetime2 NOT NULL,
    [LastModificationTime] datetime2 NULL,
    [CreatedBy] nvarchar(256) NULL,
    [LastModifiedBy] nvarchar(256) NULL,
    [IsDeleted] bit NOT NULL,
    [RowVersion] rowversion NULL,
    CONSTRAINT [PK_ProjectIntegrations] PRIMARY KEY ([Id]),
    CONSTRAINT [FK_ProjectIntegrations_Projects_ProjectId] FOREIGN KEY ([ProjectId]) REFERENCES [prj].[Projects] ([Id]) ON DELETE CASCADE
);

CREATE INDEX [IX_ProjectIntegrations_ProjectId] ON [prj].[ProjectIntegrations] ([ProjectId]);

CREATE INDEX [IX_ProjectIntegrations_IntegrationType] ON [prj].[ProjectIntegrations] ([IntegrationType]);

INSERT INTO [__EFMigrationsHistory] ([MigrationId], [ProductVersion])
VALUES (N'20260730_InitialCreate', N'9.0.15');

IF SCHEMA_ID(N'aud') IS NULL EXEC(N'CREATE SCHEMA [aud];');

IF SCHEMA_ID(N'prj') IS NULL EXEC(N'CREATE SCHEMA [prj];');

IF SCHEMA_ID(N'cfg') IS NULL EXEC(N'CREATE SCHEMA [cfg];');

IF SCHEMA_ID(N'adm') IS NULL EXEC(N'CREATE SCHEMA [adm];');

CREATE TABLE [aud].[Audits] (
    [Id] uniqueidentifier NOT NULL,
    [EventType] nvarchar(100) NOT NULL,
    [Timestamp] datetime2 NOT NULL,
    [UserId] uniqueidentifier NULL,
    [UserName] nvarchar(max) NULL,
    [ResourceType] nvarchar(max) NULL,
    [ResourceIdentifier] nvarchar(max) NULL,
    [Action] nvarchar(max) NULL,
    [OldValuesJson] nvarchar(max) NULL,
    [NewValuesJson] nvarchar(max) NULL,
    [DeletedSnapshotJson] nvarchar(max) NULL,
    [ExecutionTimeMs] bigint NOT NULL,
    [Browser] nvarchar(max) NULL,
    [IpAddress] nvarchar(max) NULL,
    [CorrelationId] nvarchar(max) NULL,
    [Endpoint] nvarchar(max) NULL,
    [ReplayData] nvarchar(max) NULL,
    [RowVersion] rowversion NULL,
    [CreationTime] datetime2 NOT NULL,
    [LastModificationTime] datetime2 NULL,
    [IsDeleted] bit NOT NULL,
    CONSTRAINT [PK_Audits] PRIMARY KEY ([Id])
);

CREATE TABLE [prj].[Categories] (
    [Id] uniqueidentifier NOT NULL,
    [Name] nvarchar(200) NOT NULL,
    [Description] nvarchar(1000) NULL,
    [RowVersion] rowversion NULL,
    [CreationTime] datetime2 NOT NULL,
    [LastModificationTime] datetime2 NULL,
    [IsDeleted] bit NOT NULL,
    [CreatedBy] nvarchar(max) NULL,
    [LastModifiedBy] nvarchar(max) NULL,
    CONSTRAINT [PK_Categories] PRIMARY KEY ([Id])
);

CREATE TABLE [ExampleEntities] (
    [Id] uniqueidentifier NOT NULL,
    [Name] nvarchar(200) NOT NULL,
    [CreationTime] datetime2 NOT NULL,
    [LastModificationTime] datetime2 NULL,
    [IsDeleted] bit NOT NULL,
    CONSTRAINT [PK_ExampleEntities] PRIMARY KEY ([Id])
);

CREATE TABLE [cfg].[Permissions] (
    [Id] uniqueidentifier NOT NULL,
    [ProjectId] uniqueidentifier NULL,
    [ResourceType] nvarchar(100) NOT NULL,
    [ResourceIdentifier] nvarchar(500) NOT NULL,
    [Action] nvarchar(100) NOT NULL,
    [Description] nvarchar(1000) NULL,
    [RowVersion] rowversion NULL,
    [CreationTime] datetime2 NOT NULL,
    [LastModificationTime] datetime2 NULL,
    [IsDeleted] bit NOT NULL,
    CONSTRAINT [PK_Permissions] PRIMARY KEY ([Id])
);

CREATE TABLE [cfg].[Roles] (
    [Id] uniqueidentifier NOT NULL,
    [Name] nvarchar(200) NOT NULL,
    [Description] nvarchar(1000) NULL,
    [RowVersion] rowversion NULL,
    [CreationTime] datetime2 NOT NULL,
    [LastModificationTime] datetime2 NULL,
    [IsDeleted] bit NOT NULL,
    CONSTRAINT [PK_Roles] PRIMARY KEY ([Id])
);

CREATE TABLE [adm].[Settings] (
    [Id] uniqueidentifier NOT NULL,
    [Key] nvarchar(200) NOT NULL,
    [Value] nvarchar(4000) NOT NULL,
    [Description] nvarchar(1000) NULL,
    [RowVersion] rowversion NULL,
    [CreationTime] datetime2 NOT NULL,
    [LastModificationTime] datetime2 NULL,
    [IsDeleted] bit NOT NULL,
    CONSTRAINT [PK_Settings] PRIMARY KEY ([Id])
);

CREATE TABLE [prj].[Projects] (
    [Id] uniqueidentifier NOT NULL,
    [Name] nvarchar(200) NOT NULL,
    [Description] nvarchar(2000) NULL,
    [CategoryId] uniqueidentifier NOT NULL,
    [RowVersion] rowversion NULL,
    [CreationTime] datetime2 NOT NULL,
    [LastModificationTime] datetime2 NULL,
    [IsDeleted] bit NOT NULL,
    [CreatedBy] nvarchar(max) NULL,
    [LastModifiedBy] nvarchar(max) NULL,
    CONSTRAINT [PK_Projects] PRIMARY KEY ([Id]),
    CONSTRAINT [FK_Projects_Categories_CategoryId] FOREIGN KEY ([CategoryId]) REFERENCES [prj].[Categories] ([Id]) ON DELETE NO ACTION
);

CREATE TABLE [prj].[ProjectIntegrations] (
    [Id] uniqueidentifier NOT NULL,
    [ProjectId] uniqueidentifier NOT NULL,
    [IntegrationType] nvarchar(200) NOT NULL,
    [ConfigurationJson] nvarchar(max) NULL,
    [RowVersion] rowversion NULL,
    [CreationTime] datetime2 NOT NULL,
    [LastModificationTime] datetime2 NULL,
    [IsDeleted] bit NOT NULL,
    [CreatedBy] nvarchar(max) NULL,
    [LastModifiedBy] nvarchar(max) NULL,
    CONSTRAINT [PK_ProjectIntegrations] PRIMARY KEY ([Id]),
    CONSTRAINT [FK_ProjectIntegrations_Projects_ProjectId] FOREIGN KEY ([ProjectId]) REFERENCES [prj].[Projects] ([Id]) ON DELETE CASCADE
);

CREATE INDEX [IX_Audits_Timestamp] ON [aud].[Audits] ([Timestamp]);

CREATE INDEX [IX_Audits_UserId] ON [aud].[Audits] ([UserId]);

CREATE INDEX [IX_Permissions_ProjectId] ON [cfg].[Permissions] ([ProjectId]);

CREATE INDEX [IX_Permissions_ResourceType_ResourceIdentifier_Action] ON [cfg].[Permissions] ([ResourceType], [ResourceIdentifier], [Action]);

CREATE INDEX [IX_ProjectIntegrations_ProjectId] ON [prj].[ProjectIntegrations] ([ProjectId]);

CREATE INDEX [IX_Projects_CategoryId] ON [prj].[Projects] ([CategoryId]);

CREATE UNIQUE INDEX [IX_Settings_Key] ON [adm].[Settings] ([Key]);

INSERT INTO [__EFMigrationsHistory] ([MigrationId], [ProductVersion])
VALUES (N'20260802013520_update1', N'9.0.15');

COMMIT;
GO

