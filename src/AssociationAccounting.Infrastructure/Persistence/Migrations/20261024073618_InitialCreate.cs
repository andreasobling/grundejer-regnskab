using System;
using Microsoft.EntityFrameworkCore.Migrations;
using Npgsql.EntityFrameworkCore.PostgreSQL.Metadata;

#nullable disable

namespace AssociationAccounting.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class InitialCreate : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "AccountingCategories",
                columns: table => new
                {
                    Id = table.Column<int>(type: "integer", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    AccountNumber = table.Column<int>(type: "integer", nullable: false),
                    Name = table.Column<string>(type: "character varying(200)", maxLength: 200, nullable: false),
                    Description = table.Column<string>(type: "character varying(500)", maxLength: 500, nullable: true),
                    CategoryType = table.Column<string>(type: "character varying(20)", maxLength: 20, nullable: false),
                    Role = table.Column<string>(type: "character varying(20)", maxLength: 20, nullable: false),
                    DisplayOrder = table.Column<int>(type: "integer", nullable: false),
                    IsActive = table.Column<bool>(type: "boolean", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_AccountingCategories", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "AccountingYears",
                columns: table => new
                {
                    Id = table.Column<int>(type: "integer", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    Year = table.Column<int>(type: "integer", nullable: false),
                    OpeningBalance = table.Column<decimal>(type: "numeric(14,2)", precision: 14, scale: 2, nullable: false),
                    ClosingBalance = table.Column<decimal>(type: "numeric(14,2)", precision: 14, scale: 2, nullable: true),
                    Status = table.Column<string>(type: "character varying(20)", maxLength: 20, nullable: false),
                    ClosedAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_AccountingYears", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "CategorizationRules",
                columns: table => new
                {
                    Id = table.Column<int>(type: "integer", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    Name = table.Column<string>(type: "character varying(200)", maxLength: 200, nullable: false),
                    MatchText = table.Column<string>(type: "character varying(200)", maxLength: 200, nullable: false),
                    MatchAmount = table.Column<decimal>(type: "numeric(14,2)", precision: 14, scale: 2, nullable: true),
                    IncomingOnly = table.Column<bool>(type: "boolean", nullable: true),
                    IsMembershipPayment = table.Column<bool>(type: "boolean", nullable: false),
                    Priority = table.Column<int>(type: "integer", nullable: false),
                    IsActive = table.Column<bool>(type: "boolean", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_CategorizationRules", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "AccountingYearSettings",
                columns: table => new
                {
                    Id = table.Column<int>(type: "integer", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    AccountingYearId = table.Column<int>(type: "integer", nullable: false),
                    MembershipFee = table.Column<decimal>(type: "numeric(14,2)", precision: 14, scale: 2, nullable: false),
                    PostageFee = table.Column<decimal>(type: "numeric(14,2)", precision: 14, scale: 2, nullable: false),
                    ReminderFee = table.Column<decimal>(type: "numeric(14,2)", precision: 14, scale: 2, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_AccountingYearSettings", x => x.Id);
                    table.ForeignKey(
                        name: "FK_AccountingYearSettings_AccountingYears_AccountingYearId",
                        column: x => x.AccountingYearId,
                        principalTable: "AccountingYears",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "CategoryBudgets",
                columns: table => new
                {
                    Id = table.Column<int>(type: "integer", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    AccountingYearId = table.Column<int>(type: "integer", nullable: false),
                    AccountingCategoryId = table.Column<int>(type: "integer", nullable: false),
                    Amount = table.Column<decimal>(type: "numeric(14,2)", precision: 14, scale: 2, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_CategoryBudgets", x => x.Id);
                    table.ForeignKey(
                        name: "FK_CategoryBudgets_AccountingCategories_AccountingCategoryId",
                        column: x => x.AccountingCategoryId,
                        principalTable: "AccountingCategories",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_CategoryBudgets_AccountingYears_AccountingYearId",
                        column: x => x.AccountingYearId,
                        principalTable: "AccountingYears",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "ImportBatches",
                columns: table => new
                {
                    Id = table.Column<int>(type: "integer", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    AccountingYearId = table.Column<int>(type: "integer", nullable: false),
                    FileName = table.Column<string>(type: "character varying(500)", maxLength: 500, nullable: false),
                    ImportedAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    RowsRead = table.Column<int>(type: "integer", nullable: false),
                    RowsImported = table.Column<int>(type: "integer", nullable: false),
                    RowsRejected = table.Column<int>(type: "integer", nullable: false),
                    PossibleDuplicates = table.Column<int>(type: "integer", nullable: false),
                    Errors = table.Column<string>(type: "character varying(20000)", maxLength: 20000, nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_ImportBatches", x => x.Id);
                    table.ForeignKey(
                        name: "FK_ImportBatches_AccountingYears_AccountingYearId",
                        column: x => x.AccountingYearId,
                        principalTable: "AccountingYears",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "YearCategorySnapshots",
                columns: table => new
                {
                    Id = table.Column<int>(type: "integer", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    AccountingYearId = table.Column<int>(type: "integer", nullable: false),
                    AccountingCategoryId = table.Column<int>(type: "integer", nullable: false),
                    AccountNumber = table.Column<int>(type: "integer", nullable: false),
                    Name = table.Column<string>(type: "character varying(500)", maxLength: 500, nullable: false),
                    CategoryType = table.Column<string>(type: "character varying(20)", maxLength: 20, nullable: false),
                    DisplayOrder = table.Column<int>(type: "integer", nullable: false),
                    Total = table.Column<decimal>(type: "numeric(14,2)", precision: 14, scale: 2, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_YearCategorySnapshots", x => x.Id);
                    table.ForeignKey(
                        name: "FK_YearCategorySnapshots_AccountingCategories_AccountingCatego~",
                        column: x => x.AccountingCategoryId,
                        principalTable: "AccountingCategories",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_YearCategorySnapshots_AccountingYears_AccountingYearId",
                        column: x => x.AccountingYearId,
                        principalTable: "AccountingYears",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "CategorizationRuleLine",
                columns: table => new
                {
                    Id = table.Column<int>(type: "integer", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    CategorizationRuleId = table.Column<int>(type: "integer", nullable: false),
                    AccountingCategoryId = table.Column<int>(type: "integer", nullable: false),
                    FixedAmount = table.Column<decimal>(type: "numeric(14,2)", precision: 14, scale: 2, nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_CategorizationRuleLine", x => x.Id);
                    table.ForeignKey(
                        name: "FK_CategorizationRuleLine_AccountingCategories_AccountingCateg~",
                        column: x => x.AccountingCategoryId,
                        principalTable: "AccountingCategories",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_CategorizationRuleLine_CategorizationRules_CategorizationRu~",
                        column: x => x.CategorizationRuleId,
                        principalTable: "CategorizationRules",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "BankTransactions",
                columns: table => new
                {
                    Id = table.Column<int>(type: "integer", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    AccountingYearId = table.Column<int>(type: "integer", nullable: false),
                    ImportBatchId = table.Column<int>(type: "integer", nullable: false),
                    TransactionDate = table.Column<DateOnly>(type: "date", nullable: false),
                    ValueDate = table.Column<DateOnly>(type: "date", nullable: true),
                    Description = table.Column<string>(type: "character varying(500)", maxLength: 500, nullable: false),
                    AdditionalText = table.Column<string>(type: "character varying(2000)", maxLength: 2000, nullable: true),
                    Amount = table.Column<decimal>(type: "numeric(14,2)", precision: 14, scale: 2, nullable: false),
                    BankBalance = table.Column<decimal>(type: "numeric(14,2)", precision: 14, scale: 2, nullable: true),
                    ExternalTransactionId = table.Column<string>(type: "character varying(500)", maxLength: 500, nullable: true),
                    SourceRowNumber = table.Column<int>(type: "integer", nullable: false),
                    CategorizationStatus = table.Column<string>(type: "character varying(30)", maxLength: 30, nullable: false),
                    Confidence = table.Column<string>(type: "character varying(20)", maxLength: 20, nullable: false),
                    SuggestionReason = table.Column<string>(type: "character varying(500)", maxLength: 500, nullable: true),
                    VoucherNumber = table.Column<string>(type: "character varying(500)", maxLength: 500, nullable: true),
                    Comment = table.Column<string>(type: "character varying(2000)", maxLength: 2000, nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_BankTransactions", x => x.Id);
                    table.ForeignKey(
                        name: "FK_BankTransactions_AccountingYears_AccountingYearId",
                        column: x => x.AccountingYearId,
                        principalTable: "AccountingYears",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_BankTransactions_ImportBatches_ImportBatchId",
                        column: x => x.ImportBatchId,
                        principalTable: "ImportBatches",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "TransactionAllocations",
                columns: table => new
                {
                    Id = table.Column<int>(type: "integer", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    BankTransactionId = table.Column<int>(type: "integer", nullable: false),
                    AccountingCategoryId = table.Column<int>(type: "integer", nullable: false),
                    Amount = table.Column<decimal>(type: "numeric(14,2)", precision: 14, scale: 2, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_TransactionAllocations", x => x.Id);
                    table.ForeignKey(
                        name: "FK_TransactionAllocations_AccountingCategories_AccountingCateg~",
                        column: x => x.AccountingCategoryId,
                        principalTable: "AccountingCategories",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_TransactionAllocations_BankTransactions_BankTransactionId",
                        column: x => x.BankTransactionId,
                        principalTable: "BankTransactions",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "TransactionAuditEntries",
                columns: table => new
                {
                    Id = table.Column<int>(type: "integer", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    BankTransactionId = table.Column<int>(type: "integer", nullable: false),
                    Timestamp = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    Change = table.Column<string>(type: "character varying(2000)", maxLength: 2000, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_TransactionAuditEntries", x => x.Id);
                    table.ForeignKey(
                        name: "FK_TransactionAuditEntries_BankTransactions_BankTransactionId",
                        column: x => x.BankTransactionId,
                        principalTable: "BankTransactions",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "TransactionReviews",
                columns: table => new
                {
                    Id = table.Column<int>(type: "integer", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    BankTransactionId = table.Column<int>(type: "integer", nullable: false),
                    ReviewType = table.Column<string>(type: "character varying(40)", maxLength: 40, nullable: false),
                    ExpectedAmount = table.Column<decimal>(type: "numeric(14,2)", precision: 14, scale: 2, nullable: true),
                    ActualAmount = table.Column<decimal>(type: "numeric(14,2)", precision: 14, scale: 2, nullable: true),
                    Note = table.Column<string>(type: "character varying(1000)", maxLength: 1000, nullable: true),
                    IsResolved = table.Column<bool>(type: "boolean", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_TransactionReviews", x => x.Id);
                    table.ForeignKey(
                        name: "FK_TransactionReviews_BankTransactions_BankTransactionId",
                        column: x => x.BankTransactionId,
                        principalTable: "BankTransactions",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateIndex(
                name: "IX_AccountingCategories_AccountNumber",
                table: "AccountingCategories",
                column: "AccountNumber",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_AccountingYears_Year",
                table: "AccountingYears",
                column: "Year",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_AccountingYearSettings_AccountingYearId",
                table: "AccountingYearSettings",
                column: "AccountingYearId",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_BankTransactions_AccountingYearId_TransactionDate",
                table: "BankTransactions",
                columns: new[] { "AccountingYearId", "TransactionDate" });

            migrationBuilder.CreateIndex(
                name: "IX_BankTransactions_ImportBatchId",
                table: "BankTransactions",
                column: "ImportBatchId");

            migrationBuilder.CreateIndex(
                name: "IX_CategorizationRuleLine_AccountingCategoryId",
                table: "CategorizationRuleLine",
                column: "AccountingCategoryId");

            migrationBuilder.CreateIndex(
                name: "IX_CategorizationRuleLine_CategorizationRuleId",
                table: "CategorizationRuleLine",
                column: "CategorizationRuleId");

            migrationBuilder.CreateIndex(
                name: "IX_CategoryBudgets_AccountingCategoryId",
                table: "CategoryBudgets",
                column: "AccountingCategoryId");

            migrationBuilder.CreateIndex(
                name: "IX_CategoryBudgets_AccountingYearId_AccountingCategoryId",
                table: "CategoryBudgets",
                columns: new[] { "AccountingYearId", "AccountingCategoryId" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_ImportBatches_AccountingYearId",
                table: "ImportBatches",
                column: "AccountingYearId");

            migrationBuilder.CreateIndex(
                name: "IX_TransactionAllocations_AccountingCategoryId",
                table: "TransactionAllocations",
                column: "AccountingCategoryId");

            migrationBuilder.CreateIndex(
                name: "IX_TransactionAllocations_BankTransactionId",
                table: "TransactionAllocations",
                column: "BankTransactionId");

            migrationBuilder.CreateIndex(
                name: "IX_TransactionAuditEntries_BankTransactionId",
                table: "TransactionAuditEntries",
                column: "BankTransactionId");

            migrationBuilder.CreateIndex(
                name: "IX_TransactionReviews_BankTransactionId",
                table: "TransactionReviews",
                column: "BankTransactionId");

            migrationBuilder.CreateIndex(
                name: "IX_YearCategorySnapshots_AccountingCategoryId",
                table: "YearCategorySnapshots",
                column: "AccountingCategoryId");

            migrationBuilder.CreateIndex(
                name: "IX_YearCategorySnapshots_AccountingYearId",
                table: "YearCategorySnapshots",
                column: "AccountingYearId");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "AccountingYearSettings");

            migrationBuilder.DropTable(
                name: "CategorizationRuleLine");

            migrationBuilder.DropTable(
                name: "CategoryBudgets");

            migrationBuilder.DropTable(
                name: "TransactionAllocations");

            migrationBuilder.DropTable(
                name: "TransactionAuditEntries");

            migrationBuilder.DropTable(
                name: "TransactionReviews");

            migrationBuilder.DropTable(
                name: "YearCategorySnapshots");

            migrationBuilder.DropTable(
                name: "CategorizationRules");

            migrationBuilder.DropTable(
                name: "BankTransactions");

            migrationBuilder.DropTable(
                name: "AccountingCategories");

            migrationBuilder.DropTable(
                name: "ImportBatches");

            migrationBuilder.DropTable(
                name: "AccountingYears");
        }
    }
}
