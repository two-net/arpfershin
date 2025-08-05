namespace MemoryLeakSamples
{
    public class MemoryLeakExamples
    {
        private static List<object> _staticList = new List<object>();
        private Timer _timer;
        private FileStream _fileStream;

        // 1. Event Handler Memory Leak
        public class Publisher
        {
            public event Action<string> OnMessage;
            
            public void SendMessage(string message)
            {
                OnMessage?.Invoke(message);
            }
        }

        public class Subscriber
        {
            private string _name;
            
            public Subscriber(string name, Publisher publisher)
            {
                _name = name;
                // Memory leak: subscribing to event but never unsubscribing
                publisher.OnMessage += HandleMessage;
            }
            
            private void HandleMessage(string message)
            {
                Console.WriteLine($"{_name} received: {message}");
            }
        }

        // 2. Static Collection Memory Leak
        public void AddToStaticCollection(object item)
        {
            // Memory leak: items are never removed from static collection
            _staticList.Add(item);
        }

        // 3. Timer Memory Leak
        public void StartLeakyTimer()
        {
            // Memory leak: timer is never disposed
            _timer = new Timer(callback: _ => 
            {
                Console.WriteLine("Timer tick");
            }, state: null, dueTime: 1000, period: 1000);
        }

        // 4. FileStream Memory Leak
        public string ReadFileWithLeak(string filePath)
        {
            // Memory leak: FileStream is never disposed
            _fileStream = new FileStream(filePath, FileMode.Open);
            using (var reader = new StreamReader(_fileStream))
            {
                return reader.ReadToEnd();
            }
            // FileStream remains open and undisposed
        }

        // 5. Circular Reference Memory Leak
        public class Parent
        {
            public List<Child> Children { get; set; } = new List<Child>();
            public string Name { get; set; }
        }

        public class Child
        {
            public Parent Parent { get; set; }
            public string Name { get; set; }
        }

        public void CreateCircularReference()
        {
            var parent = new Parent { Name = "Parent" };
            var child = new Child { Name = "Child", Parent = parent };
            
            // Circular reference that prevents garbage collection
            parent.Children.Add(child);
            
            // Objects go out of scope but circular reference prevents cleanup
        }

        // 6. Delegate Memory Leak
        public class CallbackManager
        {
            private List<Action> _callbacks = new List<Action>();
            
            public void RegisterCallback(Action callback)
            {
                // Memory leak: callbacks are never removed
                _callbacks.Add(callback);
            }
            
            public void ExecuteCallbacks()
            {
                foreach (var callback in _callbacks)
                {
                    callback?.Invoke();
                }
            }
        }

        // 7. Task Memory Leak (fire-and-forget)
        public void StartFireAndForgetTask()
        {
            // Memory leak: Task is started but never awaited or disposed
            Task.Run(async () =>
            {
                await Task.Delay(10000);
                Console.WriteLine("Long running task completed");
            });
        }

        // 8. WaitHandle Memory Leak
        public void CreateWaitHandleLeak()
        {
            // Memory leak: WaitHandle is never disposed
            var waitHandle = new ManualResetEvent(false);
            
            Task.Run(() =>
            {
                Thread.Sleep(5000);
                waitHandle.Set();
            });
            
            waitHandle.WaitOne();
            // waitHandle is never disposed
        }

        // 9. Large Object Heap (LOH) Leak
        public void CreateLargeObjectLeak()
        {
            // Memory leak: large arrays accumulate without cleanup
            var largeArray = new byte[100000]; // > 85KB goes to LOH
            _staticList.Add(largeArray);
        }

        // 10. Finalizer Memory Leak
        public class LeakyFinalizableObject
        {
            private byte[] _largeData;
            
            public LeakyFinalizableObject()
            {
                _largeData = new byte[1024 * 1024]; // 1MB
            }
            
            // Finalizer that never gets called due to circular references
            ~LeakyFinalizableObject()
            {
                // Cleanup code that may never execute
                _largeData = null;
            }
        }

        // Example usage method
        public void DemonstrateMemoryLeaks()
        {
            // Create event handler leak
            var publisher = new Publisher();
            for (int i = 0; i < 100; i++)
            {
                new Subscriber($"Subscriber{i}", publisher);
            }

            // Create static collection leak
            for (int i = 0; i < 1000; i++)
            {
                AddToStaticCollection(new object());
            }

            // Create timer leak
            StartLeakyTimer();

            // Create file stream leak
            try
            {
                ReadFileWithLeak("test.txt");
            }
            catch (FileNotFoundException)
            {
                // File doesn't exist, but leak still occurs
            }

            // Create circular reference leak
            for (int i = 0; i < 50; i++)
            {
                CreateCircularReference();
            }

            // Create callback manager leak
            var callbackManager = new CallbackManager();
            for (int i = 0; i < 100; i++)
            {
                int captured = i; // Closure captures variable
                callbackManager.RegisterCallback(() => Console.WriteLine($"Callback {captured}"));
            }

            // Create fire-and-forget task leak
            for (int i = 0; i < 10; i++)
            {
                StartFireAndForgetTask();
            }

            // Create wait handle leak
            CreateWaitHandleLeak();

            // Create large object heap leak
            for (int i = 0; i < 20; i++)
            {
                CreateLargeObjectLeak();
            }

            // Create finalizable object leak
            for (int i = 0; i < 100; i++)
            {
                var obj = new LeakyFinalizableObject();
                _staticList.Add(obj); // Prevents garbage collection
            }
        }

        // Cleanup method (demonstrates proper resource management)
        public void Dispose()
        {
            _timer?.Dispose();
            _fileStream?.Dispose();
            _staticList.Clear();
        }
    }

    // Program entry point for testing
    class Program
    {
        static void Main(string[] args)
        {
            var examples = new MemoryLeakExamples();
            
            Console.WriteLine("Creating memory leaks for Infer# analysis...");
            examples.DemonstrateMemoryLeaks();
            
            Console.WriteLine("Memory leaks created. Run Infer# to detect them.");
            Console.WriteLine("Press any key to exit...");
            Console.ReadKey();
            
            // Note: Dispose is called but many leaks have already occurred
            examples.Dispose();
        }
    }
}