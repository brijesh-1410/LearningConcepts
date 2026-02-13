// See https://aka.ms/new-console-template for more information

using System.Diagnostics;
using System.Security.Cryptography.X509Certificates;
using System.Threading;
Console.WriteLine("Hello, World!");


void Breakline() {
    Console.WriteLine("--------------------------------------");
}

//Thread property example
//Thread is a unit of execution within a process, and it has several properties that can be used to control its behavior and characteristics. Some of the common thread properties include:
//1. Name: This property allows you to assign a name to a thread, which can be useful for debugging and logging purposes.
//2. IsAlive: This property indicates whether a thread is currently running or has completed its execution.
//3. Priority: This property allows you to set the priority of a thread, which can affect the order in which threads are scheduled for execution. The priority can be set to one of the following values: Lowest, BelowNormal, Normal, AboveNormal, Highest.
//4. ThreadState: This property indicates the current state of a thread, such as Running, Suspended, or Stopped.
//5. IsBackground: This property indicates whether a thread is a background thread or a foreground thread. Background threads are automatically terminated when all foreground threads have completed their execution, while foreground threads keep the application running until they have completed their execution.
//...
void ThreadExample0() {
    //Thread property
    Thread t0 = Thread.CurrentThread;
    t0.Name = "Main t";
    var isAlive = t0.IsAlive;
    t0.Priority = ThreadPriority.Normal;

    Console.WriteLine(t0.Name);
    Console.WriteLine(Thread.CurrentThread.Name);
    Console.WriteLine(isAlive);
}

Breakline();
ThreadExample0();
ThreadExample1();
ThreadExample2();
ThreadExample3();
ThreadExample4();

//Threadpool example
//Thread pool is a collection of worker threads that are managed by the .NET runtime,
//and can be used to execute tasks in the background without the need to
//create and manage individual threads. Thread pool threads are typically used for short-lived tasks
//that do not require a lot of resources, and can be reused for multiple tasks,
//which can improve performance and reduce resource usage.
void ThreadExample4() {
    Console.WriteLine("Main thread started");
    void MethodX(int threadNumber)
    {
        for (int i = 0; i < 10; i++)
        {
            if (threadNumber == 1 && i == 5)
            {
                Thread.Sleep(5000); //sleep for 5 seconds
            }
            Console.WriteLine("Method {0} -> Execution {1}", String.Format("Thread {0}", threadNumber), i);
        }
    }
    ThreadPool.QueueUserWorkItem(_ => MethodX(1));
    ThreadPool.QueueUserWorkItem(_ => MethodX(2));
    ThreadPool.QueueUserWorkItem(_ => MethodX(3));
    ThreadPool.QueueUserWorkItem(_ => MethodX(4));
    Console.WriteLine("Main thread completed");
}

//Deadlock example
void ThreadExample3() {

    NoDeadlockWithTimeout();

    //Deadlock is a situation where two or more threads are blocked forever,
    //waiting for each other to release a resource. This can happen when two
    //threads are trying to acquire the same locks in different order.
    void Deadlock() {
        Console.WriteLine("Main thread started");
        object _lock1 = new object();
        object _lock2 = new object();
        void MethodA()
        {
            lock (_lock1)
            {
                Console.WriteLine("Method A acquired lock 1");
                Thread.Sleep(1000);
                lock (_lock2)
                {
                    Console.WriteLine("Method A acquired lock 2");
                }
            }
        }
        void MethodB()
        {
            lock (_lock2)
            {
                Console.WriteLine("Method B acquired lock 2");
                Thread.Sleep(1000);
                lock (_lock1)
                {
                    Console.WriteLine("Method B acquired lock 1");
                }
            }
        }
        Thread t1 = new Thread(() => MethodA());
        Thread t2 = new Thread(() => MethodB());
        t1.Start();
        t2.Start();
        t1.Join();
        t2.Join();
        Console.WriteLine("Main thread Ended");
    }

    //To avoid deadlock, we can acquire locks in the same order in both methods.
    void NoDeadlock() {
        Console.WriteLine("Main thread started");
        object _lock1 = new object();
        object _lock2 = new object();
        void MethodA()
        {
            lock (_lock1)
            {
                Console.WriteLine("Method A acquired lock 1");
                Thread.Sleep(1000);
                lock (_lock2)
                {
                    Console.WriteLine("Method A acquired lock 2");
                }
            }
        }
        void MethodB()
        {
            lock (_lock1) // acquire lock in same order as MethodA
            {
                Console.WriteLine("Method B acquired lock 1");
                Thread.Sleep(1000);
                lock (_lock2)
                {
                    Console.WriteLine("Method B acquired lock 2");
                }
            }
        }
        Thread t1 = new Thread(() => MethodA());
        Thread t2 = new Thread(() => MethodB());
        t1.Start();
        t2.Start();
        t1.Join();
        t2.Join();
        Console.WriteLine("Main thread Ended");
    }

    //To avoid deadlock, we can also use Monitor.TryEnter method to acquire locks with timeout,
    //this way if one thread is waiting for a lock for too long, it can give up and avoid deadlock.
    void NoDeadlockWithTimeout() {
        Console.WriteLine("Main thread started");
        object _lock1 = new object();
        object _lock2 = new object();
        void MethodA()
        {
            lock (_lock1)
            {
                Console.WriteLine("Method A acquired lock 1");
                Thread.Sleep(1000);
                if (Monitor.TryEnter(_lock2, TimeSpan.FromSeconds(2))) // try to acquire lock with timeout
                {
                    try
                    {
                        Console.WriteLine("Method A acquired lock 2");
                    }
                    finally
                    {
                        Monitor.Exit(_lock2);
                    }
                }
                else
                {
                    Console.WriteLine("Method A could not acquire lock 2");
                }
            }
        }
        void MethodB()
        {
            lock (_lock2)
            {
                Console.WriteLine("Method B acquired lock 2");
                Thread.Sleep(1000);
                if (Monitor.TryEnter(_lock1, TimeSpan.FromSeconds(2))) // try to acquire lock with timeout
                {
                    try
                    {
                        Console.WriteLine("Method B acquired lock 1");
                    }
                    finally
                    {
                        Monitor.Exit(_lock1);
                    }
                }
                else
                {
                    Console.WriteLine("Method B could not acquire lock 1");
                }
            }
        }
        Thread t1 = new Thread(() => MethodA());
        Thread t2 = new Thread(() => MethodB());
        t1.Start();
        t2.Start();
        t1.Join();
        t2.Join();
        Console.WriteLine("Main thread Ended");
    }
}



//MAINTAIN SHARED RESOURCE - THREAD SAFE WAY - race condition
void ThreadExample2()
{
    Console.WriteLine("Main thread started");

    int sumX = 0;

    object _lock = new object(); // lock object for thread synchronization 

    void sum() {
        for (int i = 0; i < 50000; i++)
        {
            //sumX++; // different value of sum as shared my multiple thread, different result every time, not thread safe

            //way1 - interlocked way
            Interlocked.Increment(ref sumX); // thread safe way to increment sumX, consistant result every time

            //way2 - lock way
            lock (_lock) // lock is used to synchronize access to the shared resource (sumX) and ensure that only one thread can access it at a time, this way we can avoid
            {
                sumX++;
            }

            //interlocked way is faster than lock way because lock is more expensive
            //than interlocked, but lock is more flexible than interlocked,
            //we can use lock to protect multiple shared resources,
            //but interlocked can only protect one shared resource

            //way3  - monitor way
            // more flebility compare to lock and interlocked, w
            //we can use monitor to synchronize access to the shared resource (sumX)
            //and ensure that only one thread can access it at a time, this way we can avoid
            Monitor.Enter(_lock); // lock is used to synchronize access to the shared resource (sumX) and ensure that only one thread can access it at a time, this way we can avoid
            try
            {
                sumX++;
            }
            catch (Exception ex) { }
            finally
            {
                Monitor.Exit(_lock);
            }
    }

    //stop watch to check Lock way is faster than Interlocked way or not

   
    Stopwatch stopwatch = Stopwatch.StartNew();


    Thread t1 = new Thread(()=> sum());
    Thread t2 = new Thread(() => sum());
    Thread t3 = new Thread(() => sum());

    t1.Start();
    t2.Start();
    t3.Start();

    t1.Join();
    t2.Join();
    t3.Join();

    stopwatch.Stop();

    Console.WriteLine("Sum is {0}", sumX);

    Console.WriteLine("time taken {0}", stopwatch.ElapsedMilliseconds);

    Console.WriteLine("Main thread Ended");
}

    //join and isAlive example
    //Join method is used to wait for a thread to complete its execution before the calling thread continues. When you call the Join method on a thread, the calling thread will block until the thread on which Join was called has finished executing. This is useful when you want to ensure that a thread has completed its work before proceeding with the next steps in your program.
    //IsAlive property is used to check if a thread is currently running or has completed its execution. It returns true if the thread is still running and false if it has completed. This can be useful for monitoring the status of a thread and taking appropriate actions based on whether it is still active or not.
    
}

void ThreadExample1()
{
    Console.WriteLine("Main thread started");

    Thread t1 = new Thread(() => MethodX(1))
    {
        Name = "t1"
    };

    Thread t2 = new Thread(() => MethodX(2));

    t2.Name = "t2";

    Thread t3 = new Thread(() => MethodX(3))
    {
        Name = "t3"
    };


    t1.Start();
    t2.Start();
    t3.Start();
    //Threads

    //to force completion fo thread
    //t1.Join(); //forcefully want to wait main thread
    //t1.Join(2000); //wait for 2 seconds, if thread is not completed then main thread will continue
    Console.WriteLine("Thread 1 completed");

    t2.Join();
    Console.WriteLine("Thread 2 completed");

    t3.Join();
    Console.WriteLine("Thread 3 completed");

    if (t1.IsAlive)
    {
        Console.WriteLine("Thread 1 is still alive");
    }
    else
    {
        Console.WriteLine("Thread 1 Completed XXX");
    }

    Console.WriteLine("Main thread completed");

    void MethodX(int threadNumber)
    {
        for (int i = 0; i < 10; i++)
        {
            if (threadNumber == 1 && i == 5)
            {
                Thread.Sleep(5000); //sleep for 5 seconds
            }
            Console.WriteLine("Method {0} -> Execution {1}", String.Format("Thread {0}", threadNumber), i);
        }
    }
}
