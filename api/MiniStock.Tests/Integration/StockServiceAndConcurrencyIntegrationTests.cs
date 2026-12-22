using Microsoft.EntityFrameworkCore;
using MiniStock.Application.Common.Exceptions;
using MiniStock.Application.DTOs.Products;
using MiniStock.Application.DTOs.Stock;
using MiniStock.Domain.Costing;
using Xunit;

namespace MiniStock.Tests.Integration;

/// <summary>
/// اختبارات تكامل وتزامن شاملة على ملفات SQLite حقيقية مؤقتة تغطي:
/// دورة حياة <c>ProductService</c>، الأمثلة المحلولة (1 إلى 9)، الذرّية الكاملة (All-or-Nothing)،
/// القاعدة 7 عبر <c>ValuationService</c>، التزامن الفعلي (<c>BEGIN IMMEDIATE</c>)، والتزامن المتفائل (<c>Version</c>).
/// </summary>
public sealed class StockServiceAndConcurrencyIntegrationTests
{
    /// <summary>
    /// يتحقق من دورة حياة المنتج الكاملة عبر <c>ProductService</c>:
    /// تطبيع الكود، قيمة <c>Version</c> الابتدائية وزيادتها عند التعديل، رفض التكرار وحذف منتج بحركات، والحذف الآمن.
    /// </summary>
    [Fact]
    public async Task ProductService_FullLifecycle_NormalizesCodeTracksVersionAndEnforcesRules()
    {
        // Arrange — قاعدة مؤقتة فارغة.
        await using var db = await TempSqliteDatabase.CreateAsync(seed: false);

        int createdId;
        await using (var harness = db.CreateHarness())
        {
            // Act 1 — إنشاء منتج بكود صغير مع مسافات زائدة.
            var created = await harness.ProductService.CreateAsync(new CreateProductRequest
            {
                Code = "  tst-001  ",
                Name = "Test Product",
                Unit = "kg",
                ReorderLevel = 2m
            });
            createdId = created.Id;

            // Assert 1 — تطبيع الكود إلى أحرف كبيرة مع رصيد ومتوسط صفريين.
            Assert.Equal("TST-001", created.Code);
            Assert.Equal(0m, created.QuantityOnHand);
            Assert.Equal(0m, created.AverageCost);
            Assert.True(created.IsLowStock);
        }

        // Assert 1b — التحقق من Version == 1 في سياق جديد.
        await using (var verifyCreate = db.CreateHarness())
        {
            var entity = await verifyCreate.Context.Products.AsNoTracking().SingleAsync(p => p.Id == createdId);
            Assert.Equal(1, entity.Version);
        }

        await using (var harness = db.CreateHarness())
        {
            // Act / Assert 2 — رفض تكرار الكود بحالة أحرف مختلفة.
            await Assert.ThrowsAsync<ConflictException>(() => harness.ProductService.CreateAsync(new CreateProductRequest
            {
                Code = "tst-001",
                Name = "Duplicate",
                Unit = "kg",
                ReorderLevel = 1m
            }));

            // Act 3 — تعديل البيانات الوصفية فقط.
            var updated = await harness.ProductService.UpdateAsync(createdId, new UpdateProductRequest
            {
                Name = "Test Product Updated",
                Unit = "box",
                ReorderLevel = 1.5m
            });

            Assert.Equal("TST-001", updated.Code);
            Assert.Equal("Test Product Updated", updated.Name);
            Assert.Equal("box", updated.Unit);
            Assert.Equal(1.5m, updated.ReorderLevel);
            Assert.Equal(0m, updated.QuantityOnHand);
            Assert.Equal(0m, updated.AverageCost);
        }

        // Assert 3b — التأكد من ارتفاع Version إلى 2 في سياق جديد.
        await using (var verifyUpdate = db.CreateHarness())
        {
            var entity = await verifyUpdate.Context.Products.AsNoTracking().SingleAsync(p => p.Id == createdId);
            Assert.Equal(2, entity.Version);
            Assert.Equal("TST-001", entity.Code);
        }

        // Act / Assert 4 — رفض حذف منتج بعد تسجيل حركة استلام عليه.
        await using (var harness = db.CreateHarness())
        {
            await harness.StockService.ReceiveAsync(new ReceiveStockRequest
            {
                Reference = "REC-1",
                Lines = [new ReceiveStockLineRequest { ProductId = createdId, Quantity = 1m, UnitCost = 10m }]
            });

            await Assert.ThrowsAsync<ConflictException>(() => harness.ProductService.DeleteAsync(createdId));
        }

        // Act / Assert 5 — حذف منتج بلا حركات ينجح، و GetMovementsAsync لمنتج غير موجود يرمي NotFoundException.
        await using (var harness = db.CreateHarness())
        {
            var deletable = await harness.ProductService.CreateAsync(new CreateProductRequest
            {
                Code = "TST-DEL",
                Name = "Deletable",
                Unit = "pc",
                ReorderLevel = 0m
            });

            await harness.ProductService.DeleteAsync(deletable.Id);

            await Assert.ThrowsAsync<NotFoundException>(() => harness.ProductService.GetByIdAsync(deletable.Id));
            await Assert.ThrowsAsync<NotFoundException>(() => harness.ProductService.GetMovementsAsync(99999, 1, 10));
        }
    }

    /// <summary>
    /// يتحقق من دقة حفظ نتائج الأمثلة المحلولة (1 إلى 6 و 9) في قاعدة SQLite حقيقية عبر سياقات جديدة.
    /// </summary>
    [Fact]
    public async Task StockService_WorkedExamples1To6And9_PersistAccuratelyAcrossFreshContexts()
    {
        // Arrange — إنشاء منتجين لاختبار تسلسل الأمثلة (1–5 و 9 على P1، و 6 على P2).
        await using var db = await TempSqliteDatabase.CreateAsync(seed: false);
        int p1Id;
        int p2Id;

        await using (var setup = db.CreateHarness())
        {
            p1Id = (await setup.ProductService.CreateAsync(new CreateProductRequest { Code = "EX-P1", Name = "Ex 1", Unit = "kg", ReorderLevel = 0m })).Id;
            p2Id = (await setup.ProductService.CreateAsync(new CreateProductRequest { Code = "EX-P2", Name = "Ex 2", Unit = "kg", ReorderLevel = 0m })).Id;
        }

        // Act — المثال 1: استلام أول 10 @ 5.
        await using (var h = db.CreateHarness())
        {
            await h.StockService.ReceiveAsync(new ReceiveStockRequest
            {
                Reference = "EX-1",
                Lines = [new ReceiveStockLineRequest { ProductId = p1Id, Quantity = 10m, UnitCost = 5m }]
            });
        }
        await AssertProductStateAsync(db, p1Id, expectedQty: 10m, expectedAvg: 5m);

        // Act — المثال 2: استلام ثانٍ 10 @ 8 -> متوسط 6.5.
        await using (var h = db.CreateHarness())
        {
            await h.StockService.ReceiveAsync(new ReceiveStockRequest
            {
                Reference = "EX-2",
                Lines = [new ReceiveStockLineRequest { ProductId = p1Id, Quantity = 10m, UnitCost = 8m }]
            });
        }
        await AssertProductStateAsync(db, p1Id, expectedQty: 20m, expectedAvg: 6.5m);

        // Act — المثال 3: صرف 5 -> رصيد 15، متوسط 6.5، تكلفة الحركة 6.5.
        await using (var h = db.CreateHarness())
        {
            var res = await h.StockService.IssueAsync(new IssueStockRequest
            {
                Reference = "EX-3",
                Lines = [new IssueStockLineRequest { ProductId = p1Id, Quantity = 5m }]
            });
            Assert.Equal(-5m, res.Movements[0].Quantity);
            Assert.Equal(6.5m, res.Movements[0].UnitCost);
        }
        await AssertProductStateAsync(db, p1Id, expectedQty: 15m, expectedAvg: 6.5m);

        // Act — المثال 4: صرف 15 حتى الصفر مع بقاء المتوسط 6.5.
        await using (var h = db.CreateHarness())
        {
            await h.StockService.IssueAsync(new IssueStockRequest
            {
                Reference = "EX-4",
                Lines = [new IssueStockLineRequest { ProductId = p1Id, Quantity = 15m }]
            });
        }
        await AssertProductStateAsync(db, p1Id, expectedQty: 0m, expectedAvg: 6.5m);

        // Act — المثال 5: استلام 4 @ 10 بعد الصفر يتجاهل 6.5 القديم.
        await using (var h = db.CreateHarness())
        {
            await h.StockService.ReceiveAsync(new ReceiveStockRequest
            {
                Reference = "EX-5",
                Lines = [new ReceiveStockLineRequest { ProductId = p1Id, Quantity = 4m, UnitCost = 10m }]
            });
        }
        await AssertProductStateAsync(db, p1Id, expectedQty: 4m, expectedAvg: 10m);

        // Act — المثال 6: على P2 استلام (2 @ 10) ثم (1 @ 11) -> متوسط 10.3333.
        await using (var h = db.CreateHarness())
        {
            await h.StockService.ReceiveAsync(new ReceiveStockRequest
            {
                Reference = "EX-6a",
                Lines = [new ReceiveStockLineRequest { ProductId = p2Id, Quantity = 2m, UnitCost = 10m }]
            });
            await h.StockService.ReceiveAsync(new ReceiveStockRequest
            {
                Reference = "EX-6b",
                Lines = [new ReceiveStockLineRequest { ProductId = p2Id, Quantity = 1m, UnitCost = 11m }]
            });
        }
        await AssertProductStateAsync(db, p2Id, expectedQty: 3m, expectedAvg: 10.3333m);

        // Act — المثال 9: تسوية عجز (4 -> 2) ثم فائض (2 -> 3.5) ثم تصفير (3.5 -> 0) مع ثبات المتوسط 10.
        await using (var h = db.CreateHarness())
        {
            var shortage = await h.StockService.AdjustAsync(new AdjustStockRequest { ProductId = p1Id, CountedQuantity = 2m, Reason = "Shortage" });
            Assert.Equal(-2m, shortage.Movement.Quantity);
            Assert.Equal(10m, shortage.Movement.UnitCost);

            var surplus = await h.StockService.AdjustAsync(new AdjustStockRequest { ProductId = p1Id, CountedQuantity = 3.5m, Reason = "Surplus" });
            Assert.Equal(1.5m, surplus.Movement.Quantity);
            Assert.Equal(10m, surplus.Movement.UnitCost);

            var writeOff = await h.StockService.AdjustAsync(new AdjustStockRequest { ProductId = p1Id, CountedQuantity = 0m, Reason = "Write-off" });
            Assert.Equal(-3.5m, writeOff.Movement.Quantity);
            Assert.Equal(10m, writeOff.Movement.UnitCost);
        }
        await AssertProductStateAsync(db, p1Id, expectedQty: 0m, expectedAvg: 10m);
    }

    /// <summary>
    /// يتحقق من معالجة تكرار نفس المنتج داخل مستند استلام واحد بالتسلسل،
    /// وعودة حركتين بمعرّفين مختلفين &gt; 0، ومنتج محدّث واحد، وترتيب سجل الحركات الأحدث أولاً.
    /// </summary>
    [Fact]
    public async Task StockService_ReceiveWithRepeatedProductId_ProcessesSequentiallyAndOrdersMovementsNewestFirst()
    {
        // Arrange — إنشاء منتج واحد.
        await using var db = await TempSqliteDatabase.CreateAsync(seed: false);
        int productId;
        await using (var setup = db.CreateHarness())
        {
            productId = (await setup.ProductService.CreateAsync(new CreateProductRequest
            {
                Code = "DUP-REC",
                Name = "Repeated Receive",
                Unit = "kg",
                ReorderLevel = 0m
            })).Id;
        }

        // Act — مستند استلام واحد بسطرين لنفس المنتج (10 @ 5 ثم 10 @ 8).
        StockDocumentResultDto result;
        await using (var h = db.CreateHarness())
        {
            result = await h.StockService.ReceiveAsync(new ReceiveStockRequest
            {
                Reference = "DUP-DOC",
                Lines =
                [
                    new ReceiveStockLineRequest { ProductId = productId, Quantity = 10m, UnitCost = 5m },
                    new ReceiveStockLineRequest { ProductId = productId, Quantity = 10m, UnitCost = 8m }
                ]
            });
        }

        // Assert — فحص الاستجابة ثم التأكد من ترتيب السجل في سياق جديد (الأحدث أولاً).
        Assert.Single(result.UpdatedProducts);
        Assert.Equal(20m, result.UpdatedProducts[0].QuantityOnHand);
        Assert.Equal(6.5m, result.UpdatedProducts[0].AverageCost);
        Assert.Equal(2, result.Movements.Count);
        Assert.All(result.Movements, m => Assert.True(m.Id > 0));
        Assert.NotEqual(result.Movements[0].Id, result.Movements[1].Id);

        await using var verify = db.CreateHarness();
        var movementsPage = await verify.ProductService.GetMovementsAsync(productId, 1, 10);
        Assert.Equal(2, movementsPage.TotalCount);
        Assert.Equal(8m, movementsPage.Items[0].UnitCost);
        Assert.Equal(5m, movementsPage.Items[1].UnitCost);
    }

    /// <summary>
    /// المثال المحلول 7: صرف سطرين لنفس المنتج [6, 6] من رصيد 10 يفشل بـ <see cref="InsufficientStockException"/>
    /// مع تراجع كامل وبقاء الرصيد وعدد الحركات و <c>Version</c> دون تغيير.
    /// </summary>
    [Fact]
    public async Task StockService_Example7_RepeatedProductExceedingBalance_RollsBackCompletely()
    {
        // Arrange — منتج برصيد 10 وحركة استلام واحدة.
        await using var db = await TempSqliteDatabase.CreateAsync(seed: false);
        int productId;
        int versionBefore;

        await using (var setup = db.CreateHarness())
        {
            productId = (await setup.ProductService.CreateAsync(new CreateProductRequest
            {
                Code = "EX-7",
                Name = "Example 7",
                Unit = "kg",
                ReorderLevel = 0m
            })).Id;

            await setup.StockService.ReceiveAsync(new ReceiveStockRequest
            {
                Reference = "EX-7-SEED",
                Lines = [new ReceiveStockLineRequest { ProductId = productId, Quantity = 10m, UnitCost = 5m }]
            });
        }

        await using (var before = db.CreateHarness())
        {
            versionBefore = (await before.Context.Products.AsNoTracking().SingleAsync(p => p.Id == productId)).Version;
        }

        // Act / Assert — رفض المستند بالكامل.
        await using (var act = db.CreateHarness())
        {
            await Assert.ThrowsAsync<InsufficientStockException>(() => act.StockService.IssueAsync(new IssueStockRequest
            {
                Reference = "EX-7",
                Lines =
                [
                    new IssueStockLineRequest { ProductId = productId, Quantity = 6m },
                    new IssueStockLineRequest { ProductId = productId, Quantity = 6m }
                ]
            }));
        }

        // Assert — فحص قاعدة البيانات من سياق جديد لإثبات عدم حفظ أي تغيير جزئي.
        await using var verify = db.CreateHarness();
        var product = await verify.Context.Products.AsNoTracking().SingleAsync(p => p.Id == productId);
        var movCount = await verify.Context.StockMovements.CountAsync(m => m.ProductId == productId);
        Assert.Equal(10m, product.QuantityOnHand);
        Assert.Equal(1, movCount);
        Assert.Equal(versionBefore, product.Version);
    }

    /// <summary>
    /// المثال المحلول 8: فشل السطر الثاني في مستند صرف متعدد المنتجات يلغي المستند بالكامل (All-or-Nothing).
    /// </summary>
    [Fact]
    public async Task StockService_Example8_MultiProductSecondLineFails_RollsBackEntireDocument()
    {
        // Arrange — منتج P2 برصيد 3، ومنتج P1 برصيد 4.
        await using var db = await TempSqliteDatabase.CreateAsync(seed: false);
        int p1Id;
        int p2Id;

        await using (var setup = db.CreateHarness())
        {
            p1Id = (await setup.ProductService.CreateAsync(new CreateProductRequest { Code = "EX-8-P1", Name = "P1", Unit = "kg", ReorderLevel = 0m })).Id;
            p2Id = (await setup.ProductService.CreateAsync(new CreateProductRequest { Code = "EX-8-P2", Name = "P2", Unit = "kg", ReorderLevel = 0m })).Id;

            await setup.StockService.ReceiveAsync(new ReceiveStockRequest
            {
                Reference = "SEED",
                Lines =
                [
                    new ReceiveStockLineRequest { ProductId = p2Id, Quantity = 3m, UnitCost = 10m },
                    new ReceiveStockLineRequest { ProductId = p1Id, Quantity = 4m, UnitCost = 10m }
                ]
            });
        }

        // Act / Assert — السطر الأول (P2, 1) صالح والثاني (P1, 99) غير كافٍ.
        await using (var act = db.CreateHarness())
        {
            await Assert.ThrowsAsync<InsufficientStockException>(() => act.StockService.IssueAsync(new IssueStockRequest
            {
                Reference = "EX-8",
                Lines =
                [
                    new IssueStockLineRequest { ProductId = p2Id, Quantity = 1m },
                    new IssueStockLineRequest { ProductId = p1Id, Quantity = 99m }
                ]
            }));
        }

        // Assert — بقاء المنتجين وعدد الحركات دون أي تعديل في سياق جديد.
        await using var verify = db.CreateHarness();
        var p1 = await verify.Context.Products.AsNoTracking().SingleAsync(p => p.Id == p1Id);
        var p2 = await verify.Context.Products.AsNoTracking().SingleAsync(p => p.Id == p2Id);
        var totalMovs = await verify.Context.StockMovements.CountAsync();
        Assert.Equal(3m, p2.QuantityOnHand);
        Assert.Equal(4m, p1.QuantityOnHand);
        Assert.Equal(2, totalMovs);
    }

    /// <summary>
    /// يتحقق أن وجود منتج غير معروف (99999) في مستند Receive أو Issue يرمي <see cref="AppValidationException"/>
    /// بمفتاح السطر الخاطئ (<c>lines[1].productId</c>) دون حفظ السطر السليم.
    /// </summary>
    [Fact]
    public async Task StockService_UnknownProductInReceiveOrIssue_ThrowsAppValidationAndRollsBackValidLines()
    {
        // Arrange — منتج سليم برصيد ابتدائي 5 وحركة واحدة.
        await using var db = await TempSqliteDatabase.CreateAsync(seed: false);
        int validProductId;

        await using (var setup = db.CreateHarness())
        {
            validProductId = (await setup.ProductService.CreateAsync(new CreateProductRequest
            {
                Code = "UNK-CHK",
                Name = "Valid Product",
                Unit = "kg",
                ReorderLevel = 0m
            })).Id;

            await setup.StockService.ReceiveAsync(new ReceiveStockRequest
            {
                Reference = "SEED",
                Lines = [new ReceiveStockLineRequest { ProductId = validProductId, Quantity = 5m, UnitCost = 10m }]
            });
        }

        // Act / Assert — Receive مع سطر سليم ثم سطر لمنتج غير معروف.
        await using (var actReceive = db.CreateHarness())
        {
            var receiveEx = await Assert.ThrowsAsync<AppValidationException>(() =>
                actReceive.StockService.ReceiveAsync(new ReceiveStockRequest
                {
                    Reference = "BAD-REC",
                    Lines =
                    [
                        new ReceiveStockLineRequest { ProductId = validProductId, Quantity = 2m, UnitCost = 10m },
                        new ReceiveStockLineRequest { ProductId = 99999, Quantity = 1m, UnitCost = 10m }
                    ]
                }));

            Assert.True(receiveEx.Errors.ContainsKey("lines[1].productId"));
        }

        // Act / Assert — Issue مع سطر سليم ثم سطر لمنتج غير معروف.
        await using (var actIssue = db.CreateHarness())
        {
            var issueEx = await Assert.ThrowsAsync<AppValidationException>(() =>
                actIssue.StockService.IssueAsync(new IssueStockRequest
                {
                    Reference = "BAD-ISS",
                    Lines =
                    [
                        new IssueStockLineRequest { ProductId = validProductId, Quantity = 2m },
                        new IssueStockLineRequest { ProductId = 99999, Quantity = 1m }
                    ]
                }));

            Assert.True(issueEx.Errors.ContainsKey("lines[1].productId"));
        }

        // Assert — بقاء الرصيد 5 والحركات 1 دون حفظ أي سطر جزئي.
        await using var verify = db.CreateHarness();
        var product = await verify.Context.Products.AsNoTracking().SingleAsync(p => p.Id == validProductId);
        var movCount = await verify.Context.StockMovements.CountAsync();
        Assert.Equal(5m, product.QuantityOnHand);
        Assert.Equal(1, movCount);
    }

    /// <summary>
    /// القاعدة 7 عبر <c>ValuationService</c>: ثلاثة منتجات قيمة كل منها الخام 1.004 تُقرّب أولاً إلى 1.00
    /// فيكون الإجمالي الكلي 3.00 بالضبط وليس 3.01.
    /// </summary>
    [Fact]
    public async Task ValuationService_Rule7_RoundsEachProductBeforeSumming()
    {
        // Arrange — قاعدة فارغة وإنشاء 3 منتجات واستلام 1 @ 1.004 لكل منها.
        await using var db = await TempSqliteDatabase.CreateAsync(seed: false);

        await using (var setup = db.CreateHarness())
        {
            for (var i = 1; i <= 3; i++)
            {
                var p = await setup.ProductService.CreateAsync(new CreateProductRequest
                {
                    Code = $"RND-{i}",
                    Name = $"Round {i}",
                    Unit = "pc",
                    ReorderLevel = 0m
                });

                await setup.StockService.ReceiveAsync(new ReceiveStockRequest
                {
                    Reference = $"RND-{i}",
                    Lines = [new ReceiveStockLineRequest { ProductId = p.Id, Quantity = 1m, UnitCost = 1.004m }]
                });
            }
        }

        // Act — استخراج تقرير التقييم من سياق جديد.
        await using var verify = db.CreateHarness();
        var report = await verify.ValuationService.GetReportAsync();

        // Assert — كل منتج 1.00 والإجمالي 3.00 وليس 3.01.
        Assert.Equal(3, report.Items.Count);
        Assert.All(report.Items, item => Assert.Equal(1.00m, item.Value));
        Assert.Equal(3.00m, report.GrandTotal);
    }

    /// <summary>
    /// اختبار التزامن الفعلي (<c>BEGIN IMMEDIATE</c> + <c>Default Timeout=5</c>):
    /// إطلاق صرفين متوازيين فعلياً عبر <see cref="Barrier"/> لنفس المنتج (رصيد 5، كل صرف يطلب 5)
    /// مع تهيئة كلا مثيلَي <see cref="TestServiceHarness"/> قبل الحاجز لضمان الانطلاق المتزامن الحقيقي.
    /// </summary>
    [Fact]
    public async Task StockService_ParallelIssueOnSameProduct_BeginImmediatePreventsNegativeStock()
    {
        // Arrange — إنشاء منتج برصيد 5 وحدات.
        await using var db = await TempSqliteDatabase.CreateAsync(seed: false);
        int productId;

        await using (var setup = db.CreateHarness())
        {
            productId = (await setup.ProductService.CreateAsync(new CreateProductRequest
            {
                Code = "CONC-PAR",
                Name = "Parallel Issue",
                Unit = "pc",
                ReorderLevel = 0m
            })).Id;

            await setup.StockService.ReceiveAsync(new ReceiveStockRequest
            {
                Reference = "SEED",
                Lines = [new ReceiveStockLineRequest { ProductId = productId, Quantity = 5m, UnitCost = 10m }]
            });
        }

        using var barrier = new Barrier(2);

        // Act — إنشاء مثيل مستقل لكل مهمة قبل الحاجز، ثم إطلاق عمليتَي الصرف لحظياً.
        async Task<(bool Succeeded, Exception? Error)> RunIssueAsync(int workerIndex)
        {
            await using var workerHarness = db.CreateHarness();
            barrier.SignalAndWait(TimeSpan.FromSeconds(10));

            try
            {
                await workerHarness.StockService.IssueAsync(new IssueStockRequest
                {
                    Reference = $"PAR-{workerIndex}",
                    Lines = [new IssueStockLineRequest { ProductId = productId, Quantity = 5m }]
                });
                return (true, null);
            }
            catch (Exception ex)
            {
                return (false, ex);
            }
        }

        var outcomes = await Task.WhenAll(
            Task.Run(() => RunIssueAsync(1)),
            Task.Run(() => RunIssueAsync(2)));

        // Assert — نجاح عملية واحدة، رفض الأخرى بـ InsufficientStockException، وصفر أخطاء SQLITE_BUSY غير متوقعة.
        var successCount = outcomes.Count(o => o.Succeeded);
        var insufficientCount = outcomes.Count(o => o.Error is InsufficientStockException);
        var unexpectedErrors = outcomes
            .Where(o => o.Error is not null && o.Error is not InsufficientStockException)
            .Select(o => o.Error!)
            .ToList();

        Assert.Equal(1, successCount);
        Assert.Equal(1, insufficientCount);
        Assert.Empty(unexpectedErrors);

        await using var verify = db.CreateHarness();
        var product = await verify.Context.Products.AsNoTracking().SingleAsync(p => p.Id == productId);
        var movCount = await verify.Context.StockMovements.CountAsync(m => m.ProductId == productId);
        Assert.Equal(0m, product.QuantityOnHand);
        Assert.Equal(2, movCount);
    }

    /// <summary>
    /// اختبار التزامن المتفائل عبر رمز <c>Version</c> (<c>IsConcurrencyToken</c>):
    /// عند تحميل نفس المنتج في سياقين (A و B)، ينجح حفظ A ويرتفع Version بينما يُرفض B بـ <see cref="ConflictException"/>،
    /// ويؤكد سياق ثالث (C) أن تعديل A هو المحفوظ وأن تعديل B لم يُطبَّق.
    /// </summary>
    [Fact]
    public async Task EfUnitOfWork_OptimisticConcurrency_StaleVersionThrowsConflictException()
    {
        // Arrange — إنشاء منتج ثم تحميله في سياقَين منفصلَين (A و B).
        await using var db = await TempSqliteDatabase.CreateAsync(seed: false);
        int productId;

        await using (var setup = db.CreateHarness())
        {
            productId = (await setup.ProductService.CreateAsync(new CreateProductRequest
            {
                Code = "CONC-VER",
                Name = "Initial Name",
                Unit = "pc",
                ReorderLevel = 0m
            })).Id;
        }

        await using (var harnessA = db.CreateHarness())
        await using (var harnessB = db.CreateHarness())
        {
            var productA = await harnessA.ProductRepository.GetByIdForUpdateAsync(productId);
            var productB = await harnessB.ProductRepository.GetByIdForUpdateAsync(productId);
            Assert.NotNull(productA);
            Assert.NotNull(productB);

            // Act — تعديل وحفظ في السياق A أولاً، ثم محاولة الحفظ في السياق B بالنسخة القديمة.
            productA.Name = "Updated By A";
            productA.Version++;
            await harnessA.UnitOfWork.SaveChangesAsync();

            productB.Name = "Updated By B";
            productB.Version++;
            await Assert.ThrowsAsync<ConflictException>(() => harnessB.UnitOfWork.SaveChangesAsync());
        }

        // Assert — سياق ثالث جديد (C) يؤكد أن تعديل A هو المحفوظ فقط وأن تعديل B لم يُطبَّق.
        await using var harnessC = db.CreateHarness();
        var finalProduct = await harnessC.Context.Products.AsNoTracking().SingleAsync(p => p.Id == productId);
        Assert.Equal("Updated By A", finalProduct.Name);
        Assert.Equal(2, finalProduct.Version);
    }

    /// <summary>
    /// يتحقق من الرصيد والمتوسط المحفوظين فعلياً في قاعدة البيانات عبر سياق جديد تماماً.
    /// </summary>
    private static async Task AssertProductStateAsync(
        TempSqliteDatabase db,
        int productId,
        decimal expectedQty,
        decimal expectedAvg)
    {
        await using var verify = db.CreateHarness();
        var product = await verify.Context.Products.AsNoTracking().SingleAsync(p => p.Id == productId);
        Assert.Equal(expectedQty, product.QuantityOnHand);
        Assert.Equal(expectedAvg, product.AverageCost);
    }
}
