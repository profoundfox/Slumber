using System.Collections.Generic;
using System.Linq;
using System.Net.Mail;

namespace Slumber
{
  public partial class Player : CharacterBody2D
  {
    #region Components
    
    public Raycast2D GroundCheck;

    public AnimatedSprite2D Sprite;

    public Area2D AttackArea;

    public Area2D TakeDamageArea;

    public List<Sprite2D> HealthIcons = new();

    public PlayerProperties Properties = new();

    public PauseMenu PauseMenu;

    public StateMachine STM;

    public SoundEffect TakeDamageSoundEffect;

    public ParticleEmitter2D Gore;

    #endregion

    public Player()
    {
      Main.GameManager.Player = this;
    }

    public override void EnterTree()
    {
      base.EnterTree();
      
      PauseMenu = new PauseMenu();

      var c = Core.Token.Create<CollisionShape2D>().Set(n =>
      {
        n.Shape = new RectangleShape2D(8, 20);
        n.Position = new Vector2(0, 4);
        n.SetParent(this);
      });

      var animations = AsepriteLoader.LoadAnimations(
          new TextureRegion(Core.Resource.Load<Texture2D>("Graphics/Atlas/AnimationAtlas"), new Rectangle(0, 0, 13056, 256)),
          PathTools.Combine("Content/JSON/PlayerAnimation.json")
      );

      Sprite = Core.Token.Create<AnimatedSprite2D>().Set(n =>
      {
        n.SetParent(this);
        n.Atlas = animations;
        n.Position = new Vector2(6, 9);
        n.IsLooping = true;
        n.Rounded = true;
        n.Shader = Core.Resource.Load<Effect>("Graphics/Shader/WhiteEffect").Clone();
      });

      Depth = 5;

      AttackArea = Core.Token.Create<Area2D>().Set(n =>
      {
        n.AddChild(Core.Token.Create<CollisionShape2D>().Set(c =>
          {
            c.Shape = new CircleShape2D(16);
            c.Disabled = true;
          }));
        n.SetParent(this);
        n.Name = "AttackArea";
      });

      TakeDamageSoundEffect = Core.Instance.Content.Load<SoundEffect>("Audio/SFX/takeDamage");

      var tC = c.Clone().Set(n =>
      {
        n.Position = new Vector2(0, 4);
      });

      TakeDamageArea = Core.Token.Create<Area2D>().Set(n =>
      {
        n.AddChild(tC);
        n.SetParent(this);
      });

      GroundCheck = new Raycast2D().Set(n =>
      {
        n.SetParent(this);
        n.Shape = new RayCastShape2D(new Vector2(0, 15));
        //n.Disabled = true;
        n.Position = new Vector2(0, 25);
      });

      AddHealthIcons();

      var transitionState = new TransitionState();
      var idleState = new IdleState();
      var runState = new RunState();
      var fallState = new FallState();
      var jumpState = new JumpState();
      var landingState = new LandingState();
      var wallSlideState = new WallSlideState();
      var floorAttackState = new FloorAttackState();
      var nothingState = new NothingState();

      STM = new StateMachine().Set(n =>
      {
        n.AddChild(transitionState);
        n.AddChild(idleState);
        n.AddChild(runState);
        n.AddChild(fallState);
        n.AddChild(jumpState);
        n.AddChild(landingState);
        n.AddChild(wallSlideState);
        n.AddChild(floorAttackState);
        n.AddChild(nothingState);
        n.Initial = idleState;
        n.SetParent(this);
      });

      AddMask(1);

      
      return;
      Await.Span(TimeSpan.FromSeconds(0.35f), () => 
      {
        STM.ChangeState("IdleState");
        Properties.AllowControl = true;
      });
    }

    public void AddHealthIcons()
    {
      foreach (var i in Core.Token.GetAll("Health"))
        i.QueueFree();

      float iconSize = 16;
      float spacing = 2f;

      Vector2 startPosition = new Vector2(8, 8);

      for (int i = 0; i < Main.GameManager.Persistence.MaxHealthPoints; i++)
      {
        Vector2 offset = new Vector2(i * (iconSize + spacing), 0);

        var s = new Sprite2D().Set(n =>
        {
          n.Texture = new TextureRegion(Core.Resource.Load<Texture2D>("Graphics/Atlas/HealthIconSheetSmall"), new Rectangle(0, 0, 32, 16));
          n.HFrames = 2;
          n.Position = startPosition + offset;
          n.Depth = 99;
          n.Name = "Health";
          n.Seperated = true;
          n.Material.Local = n.Material.Local with { Post = true };
          n.Frame = 1;
        });

        HealthIcons.Add(s);
      }
      
      for (int i = 0; i < Main.GameManager.Data.PlayerCurrentHealth; i++)
      {
        var icon = HealthIcons[i];
        icon.Frame = 0;
      }
    }

    public override void PhysicsProcess(float delta)
    {
      base.PhysicsProcess(delta);

      if (Main.GameManager.IsPaused)
        return;
      
      Main.GameManager.Data.PlayerViewDirection = (int)Properties.PlayerAxis.X != 0 ? (int)Properties.PlayerAxis.X : Main.GameManager.Data.PlayerViewDirection;

      MoveAndSlide(delta);

      Sprite.Shader.Parameters["overlayColor"].SetValue(Color.White.ToVector4());
    }

    public override void Process(float delta)
    {
      base.Process(delta);

      if (Main.GameManager.IsPaused)
      {
        return;
      }

      FlipSprite();
      HandleDamage();

      if (Properties.AttackCounter == 2)
        Properties.AttackCounter = 0;
    }

    public override void Submit(ProcessedBatchLayer layer)
    {
      base.Submit(layer);

      var fps = Math.Round(Core.Time.FPS);

      Color color = Color.White;

      if (fps > 20)
        color = Color.Red;
      if (fps > 40)
        color = Color.Yellow;
      if (fps >= 60)
        color = Color.Green;

      Core.ProcessedBatch.Submit(new FontRenderUnit
      {
        Params = RenderUnitParams.Identity with
        {
          Color = color,
          Position = new Vector2(625, 8),
        },
        Depth = 99,
        Font = Core.Resources.BitmapFont,
        Text = fps.ToString()
      });

      //layer.SubmitLight(t);
    }
  }
}
