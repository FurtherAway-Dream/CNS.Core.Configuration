using Autofac;
using CNS.Core.Configuration.Demo.Models.Configs;
using CNS.Core.Configuration.Demo.Models.Enums;

namespace CNS.Core.Configuration.Demo.Services;

/// <summary>
/// Demo 测试数据植入器 — 在初始化后为各点位集合填充多样化的测试数据
/// <para>只在集合为空时植入，避免覆盖用户已保存的数据</para>
/// </summary>
public static class DemoDataSeeder
{
    /// <summary>
    /// 植入所有测试数据（仅在集合为空时执行）
    /// </summary>
    public static void Seed(IContainer container)
    {
        SeedMovablePoints(container.Resolve<MovablePointsConfig>());
        SeedStation2MovablePoints(container.Resolve<Station2MovablePointsConfig>());
        SeedStation1Points(container.Resolve<Station1PointsConfig>());
    }

    // ── MovablePointsConfig：6 个示教点，每点 2~3 轴，覆盖所有新属性类型 ──────

    private static void SeedMovablePoints(MovablePointsConfig config)
    {
        if (config.Any()) return;

        // Point 0：取料点 — X+Y 双轴，Absolute，有负载
        config.AddItem(MakePoint(0, "取料点", MotionType.Absolute, loadWeight: 1.5f, pulse: 10000L,
            axes: new[] {
                MakeAxis(0, "X轴", pos: 100.5, acc: 1200, vel: 500),
                MakeAxis(1, "Y轴", pos: 200.0, acc: 1000, vel: 400)
            }));

        // Point 1：放料点 — X+Y 双轴，Absolute，有负载
        config.AddItem(MakePoint(1, "放料点", MotionType.Absolute, loadWeight: 1.5f, pulse: 10000L,
            axes: new[] {
                MakeAxis(0, "X轴", pos: 320.0, acc: 1200, vel: 500),
                MakeAxis(1, "Y轴", pos: 155.0, acc: 1000, vel: 400)
            }));

        // Point 2：抓取下降点 — Z 单轴，Relative，轻负载
        config.AddItem(MakePoint(2, "抓取下降点", MotionType.Relative, loadWeight: 2.0f, pulse: 5000L,
            axes: new[] {
                MakeAxis(2, "Z轴", pos: -50.0, acc: 500, vel: 200)
            }));

        // Point 3：旋转对准点 — R+X 双轴，Absolute，极轻负载，大脉冲当量（long 极值演示）
        config.AddItem(MakePoint(3, "旋转对准点", MotionType.Absolute, loadWeight: 0.3f, pulse: 200_000L,
            axes: new[] {
                MakeAxis(3, "R轴", pos: 45.0, acc: 200, vel: 100),
                MakeAxis(0, "X轴", pos: 250.0, acc: 1200, vel: 500)
            }));

        // Point 4：视觉检测位 — X+Y+Z 三轴，Absolute，无负载
        config.AddItem(MakePoint(4, "视觉检测位", MotionType.Absolute, loadWeight: 0.0f, pulse: 10000L,
            axes: new[] {
                MakeAxis(0, "X轴", pos: 180.0, acc: 1500, vel: 600),
                MakeAxis(1, "Y轴", pos:  90.0, acc: 1200, vel: 500),
                MakeAxis(2, "Z轴", pos: -30.0, acc:  400, vel: 150)
            }));

        // Point 5：安全退出点 — Z 单轴，Incremental（增量类型演示），无负载
        config.AddItem(MakePoint(5, "安全退出点", MotionType.Incremental, loadWeight: 0.0f, pulse: 10000L,
            axes: new[] {
                MakeAxis(2, "Z轴", pos: 0.0, acc: 800, vel: 300)
            }));
    }

    // ── Station2MovablePointsConfig：4 个示教点（ByMatchKey 策略演示） ──────────

    private static void SeedStation2MovablePoints(Station2MovablePointsConfig config)
    {
        if (config.Any()) return;

        config.AddItem(MakePoint(0, "工站2取料点", MotionType.Absolute, loadWeight: 1.2f, pulse: 8000L,
            axes: new[] {
                MakeAxis(0, "X轴", pos: 500.0, acc: 1000, vel: 450)
            }));

        config.AddItem(MakePoint(1, "工站2放料点", MotionType.Absolute, loadWeight: 1.2f, pulse: 8000L,
            axes: new[] {
                MakeAxis(0, "X轴", pos: 620.0, acc: 1000, vel: 450),
                MakeAxis(1, "Y轴", pos: 310.0, acc:  900, vel: 380)
            }));

        config.AddItem(MakePoint(2, "工站2下降点", MotionType.Relative, loadWeight: 1.8f, pulse: 5000L,
            axes: new[] {
                MakeAxis(2, "Z轴", pos: -60.0, acc: 400, vel: 180)
            }));

        config.AddItem(MakePoint(3, "工站2等待位", MotionType.Absolute, loadWeight: 0.0f, pulse: 8000L,
            axes: new[] {
                MakeAxis(0, "X轴", pos: 555.0, acc: 1000, vel: 450),
                MakeAxis(1, "Y轴", pos: 290.0, acc:  900, vel: 380)
            }));
    }

    // ── Station1PointsConfig：3 个示教点（Replace 策略演示） ───────────────────

    private static void SeedStation1Points(Station1PointsConfig config)
    {
        if (config.Any()) return;

        config.AddItem(MakePoint(0, "固定示教点1", MotionType.Absolute, loadWeight: 0.5f, pulse: 12000L,
            axes: new[] {
                MakeAxis(0, "X轴", pos:  50.0, acc: 800, vel: 350)
            }));

        config.AddItem(MakePoint(1, "固定示教点2", MotionType.Absolute, loadWeight: 0.5f, pulse: 12000L,
            axes: new[] {
                MakeAxis(0, "X轴", pos: 120.0, acc: 800, vel: 350)
            }));

        config.AddItem(MakePoint(2, "固定示教点3", MotionType.Absolute, loadWeight: 0.8f, pulse: 12000L,
            axes: new[] {
                MakeAxis(0, "X轴", pos: 190.0, acc: 800, vel: 350),
                MakeAxis(1, "Y轴", pos:  80.0, acc: 700, vel: 300)
            }));
    }

    // ── 工厂方法 ──────────────────────────────────────────────────────────────

    private static PointConfig MakePoint(
        int index,
        string pointName,
        MotionType motionType,
        float loadWeight,
        long pulse,
        AxisMovementParam[] axes)
    {
        var p = new PointConfig
        {
            Index           = index,
            Name            = pointName,
            PointName       = pointName,
            MotionType      = motionType,
            LoadWeight      = loadWeight,
            PulseEquivalent = pulse,
            Enabled         = true
        };
        foreach (var axis in axes)
            p.AddItem(axis);
        return p;
    }

    private static AxisMovementParam MakeAxis(short index, string name, double pos, double acc, double vel) =>
        new(index, name)
        {
            Position = pos,
            Acc      = acc,
            Velocity = vel,
            Dec      = acc,
            Enabled  = true
        };
}
