using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace SpringCo.Application.DTOs
{
    public sealed record AccountTypeInfo(
    string Name,
    int Rank,
    decimal AnnualInterestRate);

    public sealed record AccountTypeCatalog(
        IReadOnlyList<AccountTypeInfo> Types);
        //,AccountTypeInfo HighestRanked);
}
