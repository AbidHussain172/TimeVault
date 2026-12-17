Migrations in this folder:
  20261212064331_InitialCreate      - identity + catalogue + orders
  20261212070308_TimeVault          - empty migration (kept so already-migrated databases stay in sync)
  20261214081946_AddEcommerceModules - addresses, persistent cart, payments, reviews, order numbers, check constraints

Apply:      dotnet ef database update --project TimeVault.Web
New change: dotnet ef migrations add <Name> --project TimeVault.Web
SQL script: dotnet ef migrations script --idempotent --project TimeVault.Web -o migrate.sql   (used for production approvals)
