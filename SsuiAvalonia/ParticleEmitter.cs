using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading;
using System.Threading.Tasks;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.Primitives;
using Avalonia.Layout;
using Avalonia.Media;

namespace SolidShineUi;

/// <summary>
/// A control that emits multiple particles while active, with various properties to control the appearance and behavior of these particles.
/// </summary>
public class ParticleEmitter : TemplatedControl, IDisposable
{

    /// <summary>
    /// Create a ParticleEmitter.
    /// </summary>
    public ParticleEmitter()
    {
        cts = new CancellationTokenSource();

        rthr = new Thread(() =>
        {
            while (!cts.IsCancellationRequested)
            {
                threadRun(this);
            }
        })
        {
            Name = "ParticleEmitter",
            IsBackground = false,
        };


        //IsHitTestVisible = false;
        //Focusable = false;
    }

    #region Variables / Fields

    Thread rthr;
    CancellationTokenSource cts;

    // counters
    int emitCounter = 0;
    int updateCounter = 0;

    // values to reset counters back to after hitting 0
    int emitMax = 0;
    int updateMax = 0;

    // status variables
    volatile bool enabled = false;

    // the amount to sleep
    //int sleepAmt = 16;

    // internal call to clear all particles
    bool cullAll = false;

    #endregion

    #region Template IO

    Grid? g;

    /// <inheritdoc/>
    protected override void OnApplyTemplate(TemplateAppliedEventArgs e)
    {
        base.OnApplyTemplate(e);
        g = e.NameScope.Find<Grid>("grid");
    }

    #endregion

    #region Property Changes

    /// <inheritdoc/>
    protected override void OnPropertyChanged(AvaloniaPropertyChangedEventArgs change)
    {
        base.OnPropertyChanged(change);

        switch (change.Property.Name)
        {
            case nameof(IsEnabled):
                ParticleEmitter_IsEnabledChanged(this, change);
                break;
        }
    }

    private void ParticleEmitter_IsEnabledChanged(object sender, AvaloniaPropertyChangedEventArgs e)
    {
        IsRunning = IsEnabled;
    }

    #endregion

    #region Properties

    /// <summary>
    /// Get or set the brush that should be painted onto the particles when created.
    /// </summary>
    public IBrush? ParticleBrush { get => GetValue(ParticleBrushProperty); set => SetValue(ParticleBrushProperty, value); }

    /// <summary>The backing styled property for <see cref="ParticleBrush"/>. See the related property for details.</summary>
    public static readonly StyledProperty<IBrush?> ParticleBrushProperty
        = AvaloniaProperty.Register<ParticleEmitter, IBrush?>(nameof(ParticleBrush), Colors.Red.ToBrush());


    /// <summary>
    /// Get or set the maximum number of particles that can be alive at a time. If this number is reached, new particles
    /// will not be created until some existing ones are culled.
    /// </summary>
    /// <remarks>
    /// The default value is 100. This can be used to help with performance, with smaller numbers being more performant.
    /// If set to a value less than 0, then no new particles will be created.
    /// </remarks>
    public int MaxCount { get => GetValue(MaxCountProperty); set => SetValue(MaxCountProperty, value); }

    /// <summary>The backing styled property for <see cref="MaxCount"/>. See the related property for details.</summary>
    public static readonly StyledProperty<int> MaxCountProperty
        = AvaloniaProperty.Register<ParticleEmitter, int>(nameof(MaxCount), 100);


    /// <summary>
    /// Get or set the minimum number of update ticks that created particles should be alive for.
    /// </summary>
    /// <remarks>
    /// Each created particle will have a randomly selected lifetime value, somewhere between <see cref="MinLife"/> and <see cref="MaxLife"/>.
    /// Once that particle is created, that value will tick down on every update tick; once that value reaches 0, that particle is culled and removed.
    /// </remarks>
    public int MinLife { get => GetValue(MinLifeProperty); set => SetValue(MinLifeProperty, value); }

    /// <summary>The backing styled property for <see cref="MinLife"/>. See the related property for details.</summary>
    public static readonly StyledProperty<int> MinLifeProperty
        = AvaloniaProperty.Register<ParticleEmitter, int>(nameof(MinLife), 5);


    /// <summary>
    /// Get or set the maximum number of update ticks that created particles should be alive for.
    /// </summary>
    /// <remarks>
    /// Each created particle will have a randomly selected lifetime value, somewhere between <see cref="MinLife"/> and <see cref="MaxLife"/>.
    /// Once that particle is created, that value will tick down on every update tick; once that value reaches 0, that particle is culled and removed.
    /// </remarks>
    public int MaxLife { get => GetValue(MaxLifeProperty); set => SetValue(MaxLifeProperty, value); }

    /// <summary>The backing styled property for <see cref="MaxLife"/>. See the related property for details.</summary>
    public static readonly StyledProperty<int> MaxLifeProperty
        = AvaloniaProperty.Register<ParticleEmitter, int>(nameof(MaxLife), 20);


    /// <summary>
    /// Get or set the direction that created particles should go in. If the Vector is <c>0, 0</c>, particles will go in all directions.
    /// </summary>
    /// <remarks>
    /// If the Vector is <c>0, 0</c>, then each created particle will select and go in a random direction. If the Vector is any other value,
    /// then all particles will go in that specific direction. For best performance, use a normalized vector.
    /// </remarks>
    public Vector ParticleDirection { get => GetValue(ParticleDirectionProperty); set => SetValue(ParticleDirectionProperty, value); }

    /// <summary>The backing styled property for <see cref="ParticleDirection"/>. See the related property for details.</summary>
    public static readonly StyledProperty<Vector> ParticleDirectionProperty
        = AvaloniaProperty.Register<ParticleEmitter, Vector>(nameof(ParticleDirection), new Vector(0, 0));


    /// <summary>
    /// Get or set the minimum speed that each created particle will travel in each update tick.
    /// </summary>
    /// <remarks>
    /// Each created particle will have a randomly selected speed, somewhere between <see cref="MinSpeed"/> and <see cref="MaxSpeed"/>.
    /// Each update tick, that particle will move in its chosen direction at a distance equal to that speed.
    /// </remarks>
    public double MinSpeed { get => GetValue(MinSpeedProperty); set => SetValue(MinSpeedProperty, value); }

    /// <summary>The backing styled property for <see cref="MinSpeed"/>. See the related property for details.</summary>
    public static readonly StyledProperty<double> MinSpeedProperty
        = AvaloniaProperty.Register<ParticleEmitter, double>(nameof(MinSpeed), 1.0);


    /// <summary>
    /// Get or set the maximum speed that each created particle will travel in each update tick.
    /// </summary>
    /// <remarks>
    /// Each created particle will have a randomly selected speed, somewhere between <see cref="MinSpeed"/> and <see cref="MaxSpeed"/>.
    /// Each update tick, that particle will move in its chosen direction at a distance equal to that speed.
    /// </remarks>
    public double MaxSpeed { get => GetValue(MaxSpeedProperty); set => SetValue(MaxSpeedProperty, value); }

    /// <summary>The backing styled property for <see cref="MaxSpeed"/>. See the related property for details.</summary>
    public static readonly StyledProperty<double> MaxSpeedProperty
        = AvaloniaProperty.Register<ParticleEmitter, double>(nameof(MaxSpeed), 5.0);


    /// <summary>
    /// Get or set the minimum size that each created particle should be.
    /// </summary>
    /// <remarks>
    /// Make sure that the width and height values in <see cref="MinSize"/> are smaller than their respective values in <see cref="MaxSize"/>.
    /// <para/>
    /// Each created particle will have a randomly selected size, somewhere between <see cref="MinSize"/> and <see cref="MaxSize"/>.
    /// </remarks>
    public Size MinSize { get => GetValue(MinSizeProperty); set => SetValue(MinSizeProperty, value); }

    /// <summary>The backing styled property for <see cref="MinSize"/>. See the related property for details.</summary>
    public static readonly StyledProperty<Size> MinSizeProperty
        = AvaloniaProperty.Register<ParticleEmitter, Size>(nameof(MinSize), new Size(5, 5));


    /// <summary>
    /// Get or set the maximum size that each created particle should be.
    /// </summary>
    /// <remarks>
    /// Make sure that the width and height values in <see cref="MinSize"/> are smaller than their respective values in <see cref="MaxSize"/>.
    /// <para/>
    /// Each created particle will have a randomly selected size, somewhere between <see cref="MinSize"/> and <see cref="MaxSize"/>.
    /// </remarks>
    public Size MaxSize { get => GetValue(MaxSizeProperty); set => SetValue(MaxSizeProperty, value); }

    /// <summary>The backing styled property for <see cref="MaxSize"/>. See the related property for details.</summary>
    public static readonly StyledProperty<Size> MaxSizeProperty
        = AvaloniaProperty.Register<ParticleEmitter, Size>(nameof(MaxSize), new Size(20, 20));


    /// <summary>
    /// Get or set whether the size of particles can change while they are alive. Use <see cref="SizeChangeVariance"/> to control how much the size can change by.
    /// </summary>
    /// <remarks>
    /// The particle's height and width will change independently of each other. The sizes will never be smaller than <see cref="MinSize"/> or 
    /// larger than <see cref="MaxSize"/>.
    /// </remarks>
    public bool ChangeSizeWhileAlive { get => GetValue(ChangeSizeWhileAliveProperty); set => SetValue(ChangeSizeWhileAliveProperty, value); }

    /// <summary>The backing styled property for <see cref="ChangeSizeWhileAlive"/>. See the related property for details.</summary>
    public static readonly StyledProperty<bool> ChangeSizeWhileAliveProperty
        = AvaloniaProperty.Register<ParticleEmitter, bool>(nameof(ChangeSizeWhileAlive), false);


    /// <summary>
    /// Get or set whether the direction of particles can change while they are alive.
    /// </summary>
    public bool ChangeDirectionWhileAlive { get => GetValue(ChangeDirectionWhileAliveProperty); set => SetValue(ChangeDirectionWhileAliveProperty, value); }

    /// <summary>The backing styled property for <see cref="ChangeDirectionWhileAlive"/>. See the related property for details.</summary>
    public static readonly StyledProperty<bool> ChangeDirectionWhileAliveProperty
        = AvaloniaProperty.Register<ParticleEmitter, bool>(nameof(ChangeDirectionWhileAlive), false);


    /// <summary>
    /// Get or set the maximum amount by which the size of particles can change while they are alive, if <see cref="ChangeSizeWhileAlive"/> is set to <c>true</c>.
    /// </summary>
    /// <remarks>
    /// The particle's height and width will change independently of each other. For each, it will choose a new value somewhere between 0 and this value 
    /// to increase or decrease by.
    /// The sizes will never be smaller than <see cref="MinSize"/> or larger than <see cref="MaxSize"/>.
    /// </remarks>
    public double SizeChangeVariance { get => GetValue(SizeChangeVarianceProperty); set => SetValue(SizeChangeVarianceProperty, value); }

    /// <summary>The backing styled property for <see cref="SizeChangeVariance"/>. See the related property for details.</summary>
    public static readonly StyledProperty<double> SizeChangeVarianceProperty
        = AvaloniaProperty.Register<ParticleEmitter, double>(nameof(SizeChangeVariance), 5.0);


    /// <summary>
    /// Get or set the maxmimum angle by which the direction of particles can change while they are alive, if <see cref="ChangeDirectionWhileAlive"/> is
    /// set to <c>true</c>. The angle is measured in radians.
    /// </summary>
    /// <remarks>
    /// This is an angle measured in radians (since C# uses radians for its trigonometric functions), you can use <see cref="AngleDegreesToRadians(double)"/>
    /// to convert an angle from degrees to radians.
    /// For each particle when it changes its direction, it will choose a new value somewhere between 0 and this value and change its direction, going either
    /// clockwise or counterclockwise from its existing direction.
    /// </remarks>
    public double DirectionChangeVariance { get => GetValue(DirectionChangeVarianceProperty); set => SetValue(DirectionChangeVarianceProperty, value); }

    /// <summary>The backing styled property for <see cref="DirectionChangeVariance"/>. See the related property for details.</summary>
    public static readonly StyledProperty<double> DirectionChangeVarianceProperty
        = AvaloniaProperty.Register<ParticleEmitter, double>(nameof(DirectionChangeVariance), 1.0);


    /// <summary>
    /// Get or set the number of update ticks that a particle should wait before changing its size or direction, while <see cref="ChangeSizeWhileAlive"/>
    /// or <see cref="ChangeDirectionWhileAlive"/> are set to <c>true</c>.
    /// </summary>
    /// <remarks>
    /// This allows particles to keep their new size or direction for a period before changing again; set this to 0 to allow particles to change every tick.
    /// </remarks>
    public int VarianceCooldown { get => GetValue(VarianceCooldownProperty); set => SetValue(VarianceCooldownProperty, value); }

    /// <summary>The backing styled property for <see cref="VarianceCooldown"/>. See the related property for details.</summary>
    public static readonly StyledProperty<int> VarianceCooldownProperty
        = AvaloniaProperty.Register<ParticleEmitter, int>(nameof(VarianceCooldown), 5);


    /// <summary>
    /// Get or set how often this emitter should run an update tick, with higher values making the update tick happen less frequently.
    /// On an update tick, the emitter will update all existing particles.
    /// </summary>
    /// <remarks>
    /// This can be changed to help with performance, with higher values being more performant. A value of <c>0</c> will cause this to run every
    /// time the particle emitter checks for ticks. This should be equal to or less than <see cref="EmitRate"/>, or unintended behavior may occur.
    /// <para/>
    /// The particle emitter operates by running an internal timer on another thread, and that thread sleeps at the amount of 
    /// <see cref="SleepPeriod"/> before checking for ticks. Thus, the most often an update tick may occur is every <see cref="SleepPeriod"/>
    /// milliseconds.
    /// </remarks>
    public int UpdateRate { get => GetValue(UpdateRateProperty); set => SetValue(UpdateRateProperty, value); }

    /// <summary>The backing styled property for <see cref="UpdateRate"/>. See the related property for details.</summary>
    public static readonly StyledProperty<int> UpdateRateProperty
        = AvaloniaProperty.Register<ParticleEmitter, int>(nameof(UpdateRate), 1);


    /// <summary>
    /// Get or set how often this emitter should run an emit tick, with higher values making the emit tick happen less frequently.
    /// On an emit tick, the emitter will potentially create new particles (if <see cref="MaxCount"/> hasn't been reached).
    /// </summary>
    /// <remarks>
    /// This can be changed to help with performance, with higher values being more performant. A value of <c>0</c> will cause this to run every
    /// time the particle emitter checks for ticks. This should be equal to or greater than <see cref="UpdateRate"/>, or unintended behavior may occur.
    /// <para/>
    /// The particle emitter operates by running an internal timer on another thread, and that thread sleeps at the amount of 
    /// <see cref="SleepPeriod"/> before checking for ticks. Thus, the most often an emit tick may occur is every <see cref="SleepPeriod"/>
    /// milliseconds.
    /// </remarks>
    public int EmitRate { get => GetValue(EmitRateProperty); set => SetValue(EmitRateProperty, value); }

    /// <summary>The backing styled property for <see cref="EmitRate"/>. See the related property for details.</summary>
    public static readonly StyledProperty<int> EmitRateProperty
        = AvaloniaProperty.Register<ParticleEmitter, int>(nameof(EmitRate), 1);


    /// <summary>
    /// Get or set the minimum number of particles to create (emit) during an emit tick.
    /// </summary>
    /// <remarks>
    /// If the number of existing particles is equal to or greater than <see cref="MaxCount"/>, then no new particles will be created
    /// on an emit tick.
    /// </remarks>
    public uint EmitCountMin { get => GetValue(EmitCountMinProperty); set => SetValue(EmitCountMinProperty, value); }

    /// <summary>The backing styled property for <see cref="EmitCountMin"/>. See the related property for details.</summary>
    public static readonly StyledProperty<uint> EmitCountMinProperty
        = AvaloniaProperty.Register<ParticleEmitter, uint>(nameof(EmitCountMin), (uint)2);


    /// <summary>
    /// Get or set the maximum number of particles to create (emit) during an emit tick.
    /// </summary>
    /// <remarks>
    /// If the number of existing particles is equal to or greater than <see cref="MaxCount"/>, then no new particles will be created
    /// on an emit tick.
    /// </remarks>
    public uint EmitCountMax { get => GetValue(EmitCountMaxProperty); set => SetValue(EmitCountMaxProperty, value); }

    /// <summary>The backing styled property for <see cref="EmitCountMax"/>. See the related property for details.</summary>
    public static readonly StyledProperty<uint> EmitCountMaxProperty
        = AvaloniaProperty.Register<ParticleEmitter, uint>(nameof(EmitCountMax), (uint)7);

    #endregion

    #region Status Properties

    private int _sleepPeriod = 16;

    /// <summary>
    /// Get or set the amount that the particle emitter's thread should sleep before trying to run another tick. By default, this is 16.
    /// </summary>
    public int SleepPeriod
    {
        get => _sleepPeriod;
        set
        {
            if (IsRunning) return;
            SetAndRaise(SleepPeriodProperty, ref _sleepPeriod, value);
        }
    }

    /// <summary>The backing direct property for <see cref="SleepPeriod"/>. See the related property for details.</summary>
    public static readonly DirectProperty<ParticleEmitter, int> SleepPeriodProperty
        = AvaloniaProperty.RegisterDirect<ParticleEmitter, int>(nameof(SleepPeriod), (s) => s.SleepPeriod, (s, v) => s.SleepPeriod = v, unsetValue: 16);

#pragma warning disable CS0420 // A reference to a volatile field will not be treated as volatile

    // the volatile is more for the logic thread actually checking if it's still active
    // the "enabled" won't be changed that often

    /// <summary>
    /// Get if this particle emitter is currently enabled and running.
    /// </summary>
    public bool IsRunning { get => enabled; private set => SetAndRaise(IsRunningProperty, ref enabled, value); }

    /// <summary>The backing direct property for <see cref="IsRunning"/>. See the related property for details.</summary>
    public static readonly DirectProperty<ParticleEmitter, bool> IsRunningProperty
        = AvaloniaProperty.RegisterDirect<ParticleEmitter, bool>(nameof(IsRunning), (s) => s.IsRunning);

#pragma warning restore CS0420 // A reference to a volatile field will not be treated as volatile

    private bool _isShutdown = false;

    /// <summary>
    /// Get if this particle emitter has been shutdown. This is changed to <c>true</c> after <see cref="Shutdown"/> or <see cref="Dispose"/> is called.
    /// </summary>
    public bool IsShutdown { get => _isShutdown; private set => SetAndRaise(IsShutdownProperty, ref _isShutdown, value); }

    /// <summary>The backing direct property for <see cref="IsShutdown"/>. See the related property for details.</summary>
    public static readonly DirectProperty<ParticleEmitter, bool> IsShutdownProperty
        = AvaloniaProperty.RegisterDirect<ParticleEmitter, bool>(nameof(IsShutdown), (s) => s.IsShutdown, unsetValue: false);

    private bool _hasinitialized = false;

    /// <summary>
    /// Get if this particle emitter has been initialized. This is changed to <c>true</c> after <see cref="Start"/> is called.
    /// </summary>
    public bool HasInitialized { get => _hasinitialized; private set => SetAndRaise(HasInitializedProperty, ref _hasinitialized, value); }

    /// <summary>The backing direct property for <see cref="HasInitialized"/>. See the related property for details.</summary>
    public static readonly DirectProperty<ParticleEmitter, bool> HasInitializedProperty
        = AvaloniaProperty.RegisterDirect<ParticleEmitter, bool>(nameof(HasInitialized), (s) => s.HasInitialized, unsetValue: false);


    #endregion

    #region Emitter Commands

    /// <summary>
    /// Initialize and start the emitter.
    /// </summary>
    public void Start()
    {
        if (rthr.ThreadState == ThreadState.Running) return;
        if (IsShutdown) return;


        // let's do a bit of data validation right now
        if (EmitCountMax < EmitCountMin) // the max is less than the min, let's flip them around
        {
            uint tempEmit = EmitCountMax;
            EmitCountMax = EmitCountMin;
            EmitCountMin = tempEmit;
        }

        if (MaxLife < MinLife) // the max is less than the min, let's flip them around
        {
            int tempLife = MaxLife;
            MaxLife = MinLife;
            MinLife = tempLife;
        }

        //ParticleBrush?.Freeze();

        // updating internal properties
        emitMax = EmitRate;
        updateMax = UpdateRate;

        emitCounter = emitMax;
        updateCounter = updateMax;

        // let's get rolling
        IsRunning = true;
        HasInitialized = true;

        rthr.Start();
    }

    /// <summary>
    /// Pause the already-started emitter. <para/>
    /// If the emitter hasn't been started yet (via <see cref="Start"/>), this does nothing.
    /// </summary>
    public void Pause()
    {
        IsRunning = false;
    }

    /// <summary>
    /// Resume the emitter after it was paused. <para/>
    /// If the emitter hasn't been started yet (via <see cref="Start"/>), this does nothing.
    /// </summary>
    public void Resume()
    {
        if (!IsInitialized) return;

        emitMax = EmitRate;
        updateMax = UpdateRate;

        IsRunning = true;
    }

    /// <summary>
    /// Shutdown the emitter. Once shutdown, the emitter cannot be started or resumed again.
    /// </summary>
    public void Shutdown()
    {
        cts.Cancel();
        IsRunning = false;

        if (IsShutdown) return;
        if (rthr.ThreadState != ThreadState.Unstarted)
        {
            rthr.Join(1000);
        }
        IsShutdown = true;
    }

    /// <summary>
    /// Clear and remove all particles in this emitter.
    /// </summary>
    public void Clear()
    {
        if (IsRunning && enabled)
        {
            // we'll tell the thread to cull all, so that we're not causing any thread race issues
            cullAll = true;
        }
        else
        {
            // okay, we can just do it ourselves
            g?.Children.Clear();
        }
    }

    #endregion

    #region Emitter Logic

    Action<ParticleEmitter> threadRun = (ParticleEmitter pe) =>
    {
        Task.WaitAll(new Task[] {
            Task.Run(async () =>
            {
                if (pe.enabled)
                {
                    pe.updateCounter--;
                    pe.emitCounter--;

                    if (pe.emitCounter <= 0)
                    {
                        pe.Emit();
                        pe.emitCounter = pe.emitMax;
                    }

                    if (pe.cullAll) // told to clear all particles
                    {
                        pe.Dispatcher.Invoke(() =>
                        {
                            pe.g?.Children.Clear();
                        });
                        pe.cullAll = false;
                    }

                    if (pe.updateCounter <= 0)
                    {
                        await pe.UpdateItems();
                        pe.updateCounter = pe.updateMax;
                    }
                }
            }),
            Task.Delay(1) }); //pe.sleepAmt)});
    };

    /// <summary>
    /// Create new particles.
    /// </summary>
    void Emit()
    {
        Dispatcher.Invoke(() =>
        {
            if (g == null) return;

            if (g.Children.Count >= MaxCount) return;

            List<ParticleItem> newGuys = new List<ParticleItem>();
            Random r = new Random();
            int emitCount = r.Next((int)EmitCountMin, (int)EmitCountMax);

            for (int i = 0; i < emitCount; i++)
            {
                ParticleItem newGuy = CreateParticle();
                newGuys.Add(newGuy);
            }

            foreach (ParticleItem newGuy in newGuys)
            {
                g.Children.Add(newGuy);
            }
        });

        ParticleItem CreateParticle()
        {
            Random r = new Random();
            ParticleItem b = new ParticleItem();

            double startX = r.NextDouble() * Width;
            double startY = r.NextDouble() * Height;

            b.Background = ParticleBrush;
            b.Margin = new Thickness(startX, startY, -6000, -6000);
            b.HorizontalAlignment = HorizontalAlignment.Left;
            b.VerticalAlignment = VerticalAlignment.Top;

            b.Width = MinSize.Width + (r.NextDouble() * (MaxSize.Width - MinSize.Width));
            b.Height = MinSize.Height + (r.NextDouble() * (MaxSize.Height - MinSize.Height));
            b.Life = r.Next(MinLife, MaxLife);
            b.Acceleration = MinSpeed + (r.NextDouble() * (MaxSpeed - MinSpeed));

            if (VarianceCooldown >= 1)
            {
                b.SizeVarianceCooldown = r.Next(1, VarianceCooldown);
                b.DirectionVarianceCooldown = r.Next(1, VarianceCooldown);
            }

            if (ParticleDirection.Length == 0)
            {
                double angle = r.NextDouble() * 360;
                Vector v = GetVectorFromAngle(angle);
                b.Direction = v;
            }
            else
            {
                b.Direction = ParticleDirection;
            }

            b.UpdateVectorSpeed();

            return b;
        }
    }

    /// <summary>
    /// Convert an angle value from degrees to radians. C#'s math values use radians for its trigonometry calculations.
    /// </summary>
    /// <param name="angle">The angle value to convert, in degrees.</param>
    /// <returns>The equivalent angle amount in radians.</returns>
    public static double AngleDegreesToRadians(double angle)
    {
        return angle * (Math.PI / 180);
    }

    static Vector GetVectorFromAngle(double angle)
    {
        double angleInRadians = AngleDegreesToRadians(angle);

        // Calculate the vector components
        double x = Math.Cos(angleInRadians);
        double y = Math.Sin(angleInRadians);

        Vector v = new Vector(x, y);
        v.Normalize();

        return v;
    }

    async Task UpdateItems()
    {
        await Dispatcher.InvokeAsync(new Action(() =>
        {
            if (g == null) return;

            List<ParticleItem> cullList = new List<ParticleItem>();

            foreach (var item in g.Children)
            {
                if (item is ParticleItem pi)
                {
                    pi.Margin = AdjustMargin(pi.Margin, pi.Direction.X, 0, pi.Direction.Y, 0);
                    pi.Life--;

                    if (pi.Life <= 0)
                    {
                        cullList.Add(pi);
                    }
                    else
                    {
                        Random r = new Random();
                        if (ChangeDirectionWhileAlive)
                        {
                            if (pi.DirectionVarianceCooldown > 0)
                            {
                                pi.DirectionVarianceCooldown--;
                            }
                            else
                            {
                                double dr1 = r.NextDouble();
                                double dirVar = DirectionChangeVariance * r.NextDouble() * (dr1 >= 0.5 ? 1 : -1);

                                // Original vector
                                (double x, double y) = (pi.Direction.X, pi.Direction.Y);

                                // Calculate the rotated vector
                                double newX = x * Math.Cos(dirVar) - y * Math.Sin(dirVar);
                                double newY = x * Math.Sin(dirVar) + y * Math.Cos(dirVar);

                                pi.Direction = new Vector(newX, newY);
                                pi.UpdateVectorSpeed();

                                pi.DirectionVarianceCooldown = VarianceCooldown;
                            }
                        }

                        if (ChangeSizeWhileAlive)
                        {
                            if (pi.SizeVarianceCooldown > 0)
                            {
                                pi.SizeVarianceCooldown--;
                            }
                            else
                            {
                                // generate random numbers
                                double dr1 = r.NextDouble();
                                double sizeVar = SizeChangeVariance * r.NextDouble() * (dr1 >= 0.5 ? 1 : -1);

                                // create new width and height, and do validate values
                                double newWidth = pi.Width + sizeVar;
                                if (newWidth < 0 || newWidth < MinSize.Width) newWidth = Math.Max(0, MinSize.Width);
                                if (newWidth > MaxSize.Width) newWidth = MaxSize.Width;
                                double newHeight = pi.Height + sizeVar;
                                if (newHeight < 0 || newHeight < MinSize.Height) newHeight = Math.Max(0, MinSize.Height);
                                if (newHeight > MaxSize.Height) newHeight = MaxSize.Height;

                                // set new width and height to item
                                pi.Width = newWidth;
                                pi.Height = newHeight;

                                pi.SizeVarianceCooldown = VarianceCooldown;
                            }
                        }
                    }

                }
            }

            foreach (ParticleItem item in cullList)
            {
                g.Children.Remove(item);
            }
        }));

    }

    static Thickness AdjustMargin(Thickness t, double left = 0, double right = 0, double top = 0, double bottom = 0)
    {
        return new Thickness(t.Left + left, t.Top + top, t.Right + right, t.Bottom + bottom);
    }


    #endregion

    #region Disposing

    /// <inheritdoc/>
    public void Dispose()
    {
        Shutdown();
        GC.SuppressFinalize(this);
    }

    #endregion

    #region ParticleItem class

    private sealed class ParticleItem : Border
    {
        private double _acceleration = 1.0;

        /// <summary>
        /// The distance by which this particle should travel each update tick. If this is changed, call <see cref="UpdateVectorSpeed"/> afterward.
        /// </summary>
        public double Acceleration { get => _acceleration; set => SetAndRaise(AccelerationProperty, ref _acceleration, value); }

        /// <summary>The backing direct property for <see cref="Acceleration"/>. See the related property for details.</summary>
        public static readonly DirectProperty<ParticleItem, double> AccelerationProperty
            = AvaloniaProperty.RegisterDirect<ParticleItem, double>(nameof(Acceleration), (s) => s.Acceleration, (s, v) => s.Acceleration = v, unsetValue: 1.0);


        private int _life = 10;

        /// <summary>
        /// The amount of life this particle has left. Once it hits 0, the particle emitter will remove this particle.
        /// </summary>
        public int Life { get => _life; set => SetAndRaise(LifeProperty, ref _life, value); }

        /// <summary>The backing direct property for <see cref="Life"/>. See the related property for details.</summary>
        public static readonly DirectProperty<ParticleItem, int> LifeProperty
            = AvaloniaProperty.RegisterDirect<ParticleItem, int>(nameof(Life), (s) => s.Life, (s, v) => s.Life = v, unsetValue: 10);


        private Vector _direction = new Vector(0, 0);

        /// <summary>
        /// The direction and speed this particle should move.
        /// </summary>
        public Vector Direction { get => _direction; set => SetAndRaise(DirectionProperty, ref _direction, value); }

        /// <summary>The backing direct property for <see cref="Direction"/>. See the related property for details.</summary>
        public static readonly DirectProperty<ParticleItem, Vector> DirectionProperty
            = AvaloniaProperty.RegisterDirect<ParticleItem, Vector>(nameof(Direction), (s) => s.Direction, (s, v) => s.Direction = v, unsetValue: new Vector(0, 0));


        private int _sizeVarianceCooldown = 3;

        /// <summary>
        /// The cooldown amount before this particle will change its size (if the parent emitter is set to allow changes while alive).
        /// </summary>
        public int SizeVarianceCooldown { get => _sizeVarianceCooldown; set => SetAndRaise(SizeVarianceCooldownProperty, ref _sizeVarianceCooldown, value); }

        /// <summary>The backing direct property for <see cref="SizeVarianceCooldown"/>. See the related property for details.</summary>
        public static readonly DirectProperty<ParticleItem, int> SizeVarianceCooldownProperty
            = AvaloniaProperty.RegisterDirect<ParticleItem, int>(nameof(SizeVarianceCooldown), (s) => s.SizeVarianceCooldown, (s, v) => s.SizeVarianceCooldown = v, unsetValue: 3);


        private int _directionVarianceCooldown = 3;

        /// <summary>
        /// The cooldown amount before this particle will change its direction (if the parent emitter is set to allow changes while alive).
        /// </summary>
        public int DirectionVarianceCooldown { get => _directionVarianceCooldown; set => SetAndRaise(DirectionVarianceCooldownProperty, ref _directionVarianceCooldown, value); }

        /// <summary>The backing direct property for <see cref="DirectionVarianceCooldown"/>. See the related property for details.</summary>
        public static readonly DirectProperty<ParticleItem, int> DirectionVarianceCooldownProperty
            = AvaloniaProperty.RegisterDirect<ParticleItem, int>(nameof(DirectionVarianceCooldown), (s) => s.DirectionVarianceCooldown, (s, v) => s.DirectionVarianceCooldown = v, unsetValue: 3);


        /// <summary>
        /// Generate a new Direction value by normalizing the existing direction and applying the Acceleration value.
        /// </summary>
        public void UpdateVectorSpeed()
        {
            Vector v = Direction;
            v.Normalize();
            Direction = v * Acceleration;
        }

    }

    #endregion
}
