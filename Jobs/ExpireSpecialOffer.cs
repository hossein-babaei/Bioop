using Bioop.Data;
using Microsoft.EntityFrameworkCore;
using Quartz;
using System;
using System.Linq;
using System.Threading.Tasks;

namespace Jobs
{
    [DisallowConcurrentExecution]
    public class ExpireSpecialOffer : IJob
    {
        public async Task Execute(IJobExecutionContext context)
        {
            using var db = new BioopContext();
            var q = db.SpecialOfferQueue.Where(a => a.Status);

            if (await q.AnyAsync(a => a.IsActive))
            {
                SpecialOfferQueue queue = await q.SingleAsync(a => a.IsActive);

                if (queue.LastActive.Value.AddHours(queue.ExpireHour) < DateTime.Now)
                {
                    queue.IsActive = false;
                    db.Update(queue);

                    //checking carts
                    foreach (var item in queue.SpecialOfferQueueDetails)
                    {
                        var cartItem = await (from a in db.Order
                                              join b in db.OrderDetail on a.Id equals b.OrderId
                                              where !a.IsFinally && a.Status.Equals((byte)Bioop.Models.OrderStatus.Initial) && b.ProductId.Equals(item.ProductId)
                                              select b).SingleOrDefaultAsync();
                        if (cartItem != null)
                        {
                            cartItem.Discount = cartItem.Product.Discount;
                            db.Update(cartItem);
                        }
                    }

                    var xx = await q.OrderBy(a => a.Sort).FirstOrDefaultAsync(a => a.Sort > queue.Sort);
                    if (xx == null)
                    {
                        xx = await q.OrderBy(a => a.Sort).FirstAsync();
                    }

                    xx.IsActive = true;
                    xx.LastActive = DateTime.Now.Date;

                    db.Update(xx);
                    await db.SaveChangesAsync();

                    queue = xx;
                }
            }
            else
            {
                SpecialOfferQueue queue = await q.OrderBy(a => a.Sort).FirstOrDefaultAsync();
                queue.IsActive = true;
                queue.LastActive = DateTime.Now.Date;
                db.Update(queue);
                await db.SaveChangesAsync();
            }
        }
    }
}