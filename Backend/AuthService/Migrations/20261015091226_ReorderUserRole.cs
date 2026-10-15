using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace AuthService.Migrations
{
    /// <inheritdoc />
    public partial class ReorderUserRole : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            // Перестановка значений enum UserRole: было Admin=0/User=1, стало User=0/Admin=1.
            // EF не видит смену значений членов enum, поэтому переносим данные вручную:
            // инвертируем сохранённые значения (0 <-> 1), чтобы роли остались прежними.
            migrationBuilder.Sql(@"UPDATE ""Users"" SET ""Role"" = 1 - ""Role"";");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            // Откат: инверсия та же (операция самообратная).
            migrationBuilder.Sql(@"UPDATE ""Users"" SET ""Role"" = 1 - ""Role"";");
        }
    }
}
