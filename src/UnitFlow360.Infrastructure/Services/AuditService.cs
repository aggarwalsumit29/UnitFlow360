using Microsoft.EntityFrameworkCore;
using UnitFlow360.Infrastructure.Data;

namespace UnitFlow360.Infrastructure.Services;
public sealed record AuditRegisterRow(DateTime Date,string User,string Action,string EntityType,string EntityKey,string Details);
public sealed class AuditService
{
 public IReadOnlyList<AuditRegisterRow> GetRegister(string? search=null,DateTime? from=null,DateTime? to=null)
 {
  using var db=DatabaseBootstrapper.CreateDbContext();
  var q=db.AuditEntries.AsNoTracking().AsQueryable();
  if(from.HasValue) q=q.Where(x=>x.OccurredAtUtc>=from.Value.Date);
  if(to.HasValue) q=q.Where(x=>x.OccurredAtUtc<to.Value.Date.AddDays(1));
  if(!string.IsNullOrWhiteSpace(search)){var t=search.Trim().ToLowerInvariant();q=q.Where(x=>x.UserName.ToLower().Contains(t)||x.Action.ToLower().Contains(t)||x.EntityType.ToLower().Contains(t)||x.EntityKey.ToLower().Contains(t)|| (x.Details??"").ToLower().Contains(t));}
  return q.OrderByDescending(x=>x.OccurredAtUtc).ThenByDescending(x=>x.Id).Take(5000)
   .Select(x=>new AuditRegisterRow(x.OccurredAtUtc,x.UserName,x.Action,x.EntityType,x.EntityKey,x.Details??"")).ToList();
 }
}