using System;
using System.Collections.Generic;
using System.Reflection;
using BrainSystem.Input;
using BrainSystem.Input.RuleBased;
using BrainSystem.Runtime;
using BrainSystem.Runtime.RuleBased;
using UnityEngine;

class Sensor : MonoBehaviour { public float speed = 5; public int reads; public float ReadSpeed() { reads++; return speed; } }
class Executor : MonoBehaviour { public int calls; public float value; public void Record(float value) { calls++; this.value = value; } }
class CountingBrain : BrainBehaviour
{
    public BrainContext received;
    public Counter runner;
    public override IBrainRunner CreateRunner(BrainContext context) { received = context; return runner = new Counter(context); }
    public sealed class Counter : IBrainRunner
    {
        readonly BrainContext context;
        public int ticks;
        public Counter(BrainContext context) { this.context = context; }
        public void Tick(float dt) { ticks++; context.RefreshState(); }
    }
}
static class Program
{
    static int checks;
    static void Check(bool condition, string message) { if (!condition) throw new Exception(message); checks++; Console.WriteLine("PASS " + message); }
    static void Reject(Action action, string message) { bool failed = false; try { action(); } catch { failed = true; } Check(failed, message); }
    static ConditionNode Condition(ConditionOperator op, string value) => new ConditionNode { stateName = "speed", op = op, comparingValue = value };
    static BrainSelectionRule Select(BrainBehaviour brain, ConditionOperator op, string value, float duration) => new BrainSelectionRule { brain = brain, condition = Condition(op, value), duration = duration };
    static void Main()
    {
        var go = new GameObject();
        var sensor = go.Attach(new Sensor()); var executor = go.Attach(new Executor());
        var host = go.Attach(new BrainAgent {
            sensor = sensor, executor = executor,
            stateSchema = new StateSchema { fields = new List<StateDefinition> { new StateDefinition { stateName = "speed", type = InputValueType.Float, defaultValue = "0" } } },
            actionSchema = new ActionSchema { fields = new List<ActionDefinition> { new ActionDefinition { actionName = "record", parameters = new[] { new ActionParamDefinition { paramName = "value", type = InputValueType.Float } } } } },
            stateBindings = new List<MethodBinding> { new MethodBinding { name = "speed", methodName = "ReadSpeed" } },
            actionBindings = new List<MethodBinding> { new MethodBinding { name = "record", methodName = "Record" } }
        });
        var a = go.Attach(new CountingBrain { brainName = "A" }); var b = go.Attach(new CountingBrain { brainName = "B" });
        host.brains.Add(a); host.brains.Add(b); host.brain = a;
        host.selector.mode = BrainSelectorMode.RuleBased;
        host.selector.rules.Add(Select(a, ConditionOperator.GreaterThan, "0", 1));
        host.selector.rules.Add(Select(b, ConditionOperator.GreaterThan, "10", 2));
        var context = new BrainContext(host);
        var selection = (BrainSelectorRunner)host.CreateRunner(context);
        Check(ReferenceEquals(a.received, context) && ReferenceEquals(b.received, context), "Same-type brains receive the same context instance");
        Check(sensor.reads == 0 && executor.calls == 0, "Construction only validates; it does not read or act");
        selection.Tick(0);
        Check(selection.ActiveBrain == a && a.runner.ticks == 1 && b.runner.ticks == 0, "Only selected runner ticks");
        sensor.speed = 12; selection.Tick(0.5f);
        Check(selection.ActiveBrain == a && selection.HoldRemaining == 0.5f, "Hold blocks switching while another rule is true");
        selection.Tick(0.5f);
        Check(selection.ActiveBrain == b && b.runner.ticks == 1 && selection.HoldRemaining == 2, "Expiration selects last matching rule with new duration");
        sensor.speed = -1; selection.Tick(1);
        Check(selection.ActiveBrain == b, "Active brain remains held even when no conditions match");
        int aTicks = a.runner.ticks, bTicks = b.runner.ticks;
        selection.Tick(1);
        Check(selection.ActiveBrain == null && a.runner.ticks == aTicks && b.runner.ticks == bTicks, "No match after expiration ticks no brain");
        sensor.speed = 5; selection.Tick(0);
        Check(selection.ActiveBrain == a && a.runner.ticks == aTicks + 1 && context.State.Get<float>("speed") == 5, "Re-entry resumes existing runner and shared state");
        host.selector.rules[0].duration = 0;
        selection = (BrainSelectorRunner)host.CreateRunner(context); selection.Tick(0); sensor.speed = 12; selection.Tick(0.01f);
        Check(selection.ActiveBrain == b, "Zero duration reevaluates next frame");
        host.selector.mode = BrainSelectorMode.SingleBrain; host.brain = a;
        selection = (BrainSelectorRunner)host.CreateRunner(context); selection.Tick(10);
        Check(selection.ActiveBrain == a && a.runner.ticks == 1 && b.runner.ticks == 0, "Single mode ignores selector rules");
        // Real rule-based instances have independent action rules despite sharing their type/context.
        RuleBasedAgent MakeBrain(string value) {
            return go.Attach(new RuleBasedAgent { brainName = value, rules = new List<BrainRule> { new BrainRule {
                condition = Condition(ConditionOperator.GreaterThan, "-100"),
                command = new ThenAction { actionName = "record", parameters = new List<ActionParameterValue> { new ActionParameterValue { paramName = "value", value = value } } }
            } } });
        }
        var first = MakeBrain("1"); var second = MakeBrain("2");
        host.brains = new List<BrainBehaviour> { first, second }; host.selector.mode = BrainSelectorMode.RuleBased;
        host.selector.rules = new List<BrainSelectionRule> { Select(first, ConditionOperator.LessThan, "10", 0), Select(second, ConditionOperator.GreaterThanOrEqual, "10", 0) };
        selection = (BrainSelectorRunner)host.CreateRunner(context);
        sensor.speed = 5; selection.Tick(0); Check(executor.value == 1, "First actual rule-based instance executes its own rules");
        sensor.speed = 12; selection.Tick(0.2f); Check(executor.value == 2, "Second same-type instance executes different rules");
        foreach (float invalid in new[] { -1f, float.NaN, float.PositiveInfinity }) {
            host.selector.rules[0].duration = invalid;
            Reject(() => host.ValidateConfiguration(), "Reject invalid duration: " + invalid);
        }
        host.selector.rules[0].duration = 0;
        host.selector.rules[0].brain = a; Reject(() => host.ValidateConfiguration(), "Reject brain outside the registered list");
        host.selector.rules[0].brain = first;
        host.selector.rules[0].condition.stateName = "missing"; Reject(() => host.ValidateConfiguration(), "Reject unknown selector state");
        host.selector.rules[0].condition.stateName = "speed";
        host.brains.Add(first); Reject(() => host.ValidateConfiguration(), "Reject duplicate component reference"); host.brains.RemoveAt(2);
        var legacy = go.Attach(new BrainAgent { brain = first });
        var validate = typeof(BrainAgent).GetMethod("OnValidate", BindingFlags.Instance | BindingFlags.NonPublic);
        validate.Invoke(legacy, null); Check(legacy.brains.Count == 1 && legacy.brains[0] == first, "Migrate former single brain reference");
        legacy.brains.Clear(); validate.Invoke(legacy, null); Check(legacy.brains.Count == 0, "Migration does not undo later list removal");
        host.brain = first; host.selector.mode = BrainSelectorMode.SingleBrain;
        typeof(BrainAgent).GetMethod("OnEnable", BindingFlags.Instance | BindingFlags.NonPublic).Invoke(host, null);
        Check(host.ActiveBrain == first && host.Runner is RuleBasedRunner && host.State != null, "Host exposes active brain/runner and shared state");
        typeof(BrainAgent).GetMethod("OnDisable", BindingFlags.Instance | BindingFlags.NonPublic).Invoke(host, null);
        Check(host.Runner == null && host.State == null && host.ActiveBrain == null, "Host clears runtime selection on disable");
        Console.WriteLine(checks + " checks passed.");
    }
}