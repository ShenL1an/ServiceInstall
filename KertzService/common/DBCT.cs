using DB.Context;
using Microsoft.EntityFrameworkCore;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace KertzService2F.common
{
    public class DBCT:WiDbContext
    {
        private readonly string _connectionString;

        public DBCT(string connectionString)
        {
            _connectionString = connectionString;
        }

        protected override void OnConfiguring(DbContextOptionsBuilder optionsBuilder)
        {
            optionsBuilder
              .UseSqlServer(_connectionString, sqlOptions =>
              {
                  sqlOptions.CommandTimeout(0); // 永不逾時，適用大量查詢
              });

        }
    }
}
