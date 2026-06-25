using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace SpringCo.Application.Common
{
    public static class CacheKeys
    {
        public static string Customer(Guid id) => $"customer:{id}";
        public static string InterestRates() => "interest-rates";
        public static string AccountTypes() => "account-types";
    }
}
