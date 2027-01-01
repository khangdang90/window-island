namespace DynamicIsland.Core.Tests;

public class HardwareReadingTests
{
    [Fact]
    public void Gpu_adds_processes_per_engine_and_takes_the_busiest()
    {
        double? gpu = HardwareReading.Gpu(
        [
            ("pid_1_luid_0x0_0xA_phys_0_eng_0_engtype_3D", 10), ("pid_2_luid_0x0_0xA_phys_0_eng_0_engtype_3D", 15),
            ("pid_1_luid_0x0_0xA_phys_0_eng_4_engtype_VideoDecode", 20),
            ("pid_3_luid_0x0_0xB_phys_0_eng_0_engtype_Neural", 90),
        ]);
        Assert.Equal(25, gpu);
    }

    [Fact]
    public void Gpu_is_capped_and_missing_without_counters()
    {
        Assert.Equal(100, HardwareReading.Gpu([("pid_1_luid_0_eng_0_engtype_3D", 70), ("pid_2_luid_0_eng_0_engtype_3D", 60)]));
        Assert.Null(HardwareReading.Gpu([]));
        Assert.Null(HardwareReading.Gpu([("pid_3_luid_0_eng_0_engtype_neural", 90)]));
    }

    [Fact]
    public void Temperatures_skip_dead_sensors()
    {
        var (processor, machine) = HardwareReading.Temperatures([3331.5, 0, 3131.5]);
        Assert.Equal(60, processor!.Value, 3);
        Assert.Equal(50, machine!.Value, 3);
    }

    [Fact]
    public void One_sensor_is_not_called_the_processor()
    {
        var (processor, machine) = HardwareReading.Temperatures([3131.5]);
        Assert.Null(processor);
        Assert.Equal(40, machine!.Value, 3);
        Assert.Equal((null, null), HardwareReading.Temperatures([0]));
    }
}
