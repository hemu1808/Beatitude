using System;
using System.Threading;
using System.Threading.Tasks;
using NUnit.Framework;
using Beatitude.Core.GameState;

namespace Beatitude.Tests.EditMode.GameState
{
    [TestFixture]
    public class GameStateMachineTests
    {
        public class FakeGameState : IGameState
        {
            public string Name { get; set; } = "FakeState";
            public int EnterCount { get; private set; }
            public int ExitCount { get; private set; }
            public int UpdateCount { get; private set; }

            public Task OnEnterAsync(CancellationToken ct = default)
            {
                EnterCount++;
                return Task.CompletedTask;
            }

            public void OnUpdate(float deltaTime)
            {
                UpdateCount++;
            }

            public Task OnExitAsync(CancellationToken ct = default)
            {
                ExitCount++;
                return Task.CompletedTask;
            }
        }

        public class FakeStateA : FakeGameState { }
        public class FakeStateB : FakeGameState { }
        public class FakeStateC : FakeGameState { }

        private GameStateMachine _stateMachine;
        private StateTransitionValidator _validator;
        private FakeStateA _stateA;
        private FakeStateB _stateB;
        private FakeStateC _stateC;

        [SetUp]
        public void SetUp()
        {
            _stateA = new FakeStateA { Name = "StateA" };
            _stateB = new FakeStateB { Name = "StateB" };
            _stateC = new FakeStateC { Name = "StateC" };

            _validator = new StateTransitionValidator();
            // Custom rules for tests
            _validator.AllowTransition(typeof(FakeStateA), typeof(FakeStateB));
            _validator.AllowTransition(typeof(FakeStateB), typeof(FakeStateC));
            _validator.AllowTransition(typeof(FakeStateA), typeof(FakeStateC));

            var states = new IGameState[] { _stateA, _stateB, _stateC };
            _stateMachine = new GameStateMachine(states, _validator);
        }

        [Test]
        public async Task PushState_SetsCurrentState()
        {
            await _stateMachine.PushStateAsync<FakeStateA>();
            Assert.AreEqual(_stateA, _stateMachine.CurrentState);
        }

        [Test]
        public async Task PushState_CallsOnEnter()
        {
            await _stateMachine.PushStateAsync<FakeStateA>();
            Assert.AreEqual(1, _stateA.EnterCount);
        }

        [Test]
        public async Task PopState_CallsOnExitThenPreviousOnEnter()
        {
            await _stateMachine.PushStateAsync<FakeStateA>();
            await _stateMachine.PushStateAsync<FakeStateB>();

            Assert.AreEqual(1, _stateA.ExitCount);
            Assert.AreEqual(1, _stateB.EnterCount);

            await _stateMachine.PopStateAsync();

            Assert.AreEqual(1, _stateB.ExitCount);
            Assert.AreEqual(2, _stateA.EnterCount);
            Assert.AreEqual(_stateA, _stateMachine.CurrentState);
        }

        [Test]
        public void PopState_EmptyStack_ThrowsInvalidOperation()
        {
            Assert.ThrowsAsync<InvalidOperationException>(async () => await _stateMachine.PopStateAsync());
        }

        [Test]
        public async Task ReplaceState_ExitsThenEntersNew()
        {
            await _stateMachine.PushStateAsync<FakeStateA>();
            await _stateMachine.ReplaceStateAsync<FakeStateB>();

            Assert.AreEqual(1, _stateA.ExitCount);
            Assert.AreEqual(1, _stateB.EnterCount);
            Assert.AreEqual(_stateB, _stateMachine.CurrentState);
        }

        [Test]
        public async Task IsInState_ReturnsTrue_WhenInState()
        {
            await _stateMachine.PushStateAsync<FakeStateA>();
            Assert.IsTrue(_stateMachine.IsInState<FakeStateA>());
        }

        [Test]
        public async Task IsInState_ReturnsFalse_WhenNotInState()
        {
            await _stateMachine.PushStateAsync<FakeStateA>();
            Assert.IsFalse(_stateMachine.IsInState<FakeStateB>());
        }

        [Test]
        public async Task StateChanged_EventFired_OnPush()
        {
            bool fired = false;
            _stateMachine.StateChanged += (from, to) =>
            {
                Assert.IsNull(from);
                Assert.AreEqual(_stateA, to);
                fired = true;
            };

            await _stateMachine.PushStateAsync<FakeStateA>();
            Assert.IsTrue(fired);
        }

        [Test]
        public async Task StateChanged_EventFired_OnPop()
        {
            await _stateMachine.PushStateAsync<FakeStateA>();
            await _stateMachine.PushStateAsync<FakeStateB>();

            bool fired = false;
            _stateMachine.StateChanged += (from, to) =>
            {
                Assert.AreEqual(_stateB, from);
                Assert.AreEqual(_stateA, to);
                fired = true;
            };

            await _stateMachine.PopStateAsync();
            Assert.IsTrue(fired);
        }

        [Test]
        public async Task InvalidTransition_ThrowsInvalidOperation()
        {
            await _stateMachine.PushStateAsync<FakeStateC>();
            // Transition from C to A is not allowed
            Assert.ThrowsAsync<InvalidOperationException>(async () => await _stateMachine.PushStateAsync<FakeStateA>());
        }

        [Test]
        public async Task MultipleStates_StackBehavior()
        {
            await _stateMachine.PushStateAsync<FakeStateA>();
            await _stateMachine.PushStateAsync<FakeStateB>();
            await _stateMachine.PushStateAsync<FakeStateC>();

            Assert.AreEqual(_stateC, _stateMachine.CurrentState);

            await _stateMachine.PopStateAsync();
            Assert.AreEqual(_stateB, _stateMachine.CurrentState);

            await _stateMachine.PopStateAsync();
            Assert.AreEqual(_stateA, _stateMachine.CurrentState);
        }

        [Test]
        public async Task CurrentState_ReturnsTopOfStack()
        {
            Assert.IsNull(_stateMachine.CurrentState);
            await _stateMachine.PushStateAsync<FakeStateA>();
            Assert.AreEqual(_stateA, _stateMachine.CurrentState);
        }
    }
}
