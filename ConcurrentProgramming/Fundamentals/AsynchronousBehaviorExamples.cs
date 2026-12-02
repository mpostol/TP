//____________________________________________________________________________________________________________________________________
//
//  Copyright (C) 2026, Mariusz Postol LODZ POLAND.
//
//  To be in touch join the community by pressing the `Watch` button and get started commenting using the discussion panel at
//
//  https://github.com/mpostol/TP/discussions/182
//
//  by introducing yourself and telling us what you do with this community.
//_____________________________________________________________________________________________________________________________________

using System.Diagnostics;

namespace TP.ConcurrentProgramming.Fundamentals
{
  public class Producer<T> : IDisposable
  {
    public Producer(IProductFactory<T> factory)
    {
      m_CriticalSection = new CriticalSection<T>(factory);
      m_Timer = new Timer(x => m_CriticalSection.GenerateChar(), null, 0, 200);
    }

    #region Task-based Asynchronous Pattern (TAP)

    public async Task<T> TPAReadKeyFromKeyboardBufferAsync()
    {
      return await Task<T>.Run(() => m_CriticalSection.ReadKeyFromKeyboardBuffer());
    }

    #endregion Task-based Asynchronous Pattern (TAP)

    #region Event-based Asynchronous Pattern (EAP)

    public event EventHandler<InstanceCreationCompletedEventArgs<T>> ReadKeyFromKeyboardBufferCompleted;

    public void EAPReadKeyFromKeyboardBufferAsync()
    {
      ThreadPool.QueueUserWorkItem(x =>
      {
        T _char = m_CriticalSection.ReadKeyFromKeyboardBuffer();
        ReadKeyFromKeyboardBufferCompleted?.Invoke(this, new InstanceCreationCompletedEventArgs<T>(_char));
      }
      );
    }

    #endregion Event-based Asynchronous Pattern (EAP)

    #region Asynchronous Programming Model Pattern (APM)

    public IAsyncResult BeginReadKeyFromKeyboardBuffer(AsyncCallback callback, object parameter)
    {
      m_Caller = m_CriticalSection.ReadKeyFromKeyboardBuffer;
      return m_Caller.BeginInvoke(callback, parameter);
    }

    public T EndReadKeyFromKeyboardBuffer(IAsyncResult result)
    {
      return m_Caller.EndInvoke(result);
    }

    #endregion Asynchronous Programming Model  Pattern (APM)

    #region IDisposable Support

    private bool disposedValue = false; // To detect redundant calls

    protected virtual void Dispose(bool disposing)
    {
      if (disposedValue)
        return;
      if (disposing)
      {
        m_Timer.Dispose();
        m_CriticalSection.Dispose();
      }
      disposedValue = true;
    }

    // This code added to correctly implement the disposable pattern.
    public void Dispose()
    {
      // Do not change this code. Put cleanup code in Dispose(bool disposing) above.
      Dispose(true);
    }

    #endregion IDisposable Support

    #region private

    private delegate T AsyncMethodCaller();

    private Timer m_Timer;
    private AsyncMethodCaller m_Caller;
    private CriticalSection<T> m_CriticalSection;

    private class CriticalSection<ProductType> : IDisposable
    {
      public CriticalSection(IProductFactory<ProductType> factory)
      {
        Monitor.Enter(_lockObj);
        m_Factory = factory ?? throw new ArgumentNullException(nameof(factory));
        Monitor.Exit(_lockObj);
      }

      internal void GenerateChar()
      {
        Monitor.Enter(_lockObj);
        m_productsBuffer.Enqueue(m_Factory.Create());
        if (m_productsBuffer.Count == 1)
          m_AutoResetEvent.Set();
        Monitor.Exit(_lockObj); 
      }

      internal ProductType ReadKeyFromKeyboardBuffer()
      {
        Monitor.Enter(_lockObj);
        if (m_productsBuffer.Count == 0)
          m_AutoResetEvent.WaitOne(-1, true);
        else if (m_productsBuffer.Count == 1)
          m_AutoResetEvent.Reset();
        Debug.Assert(m_productsBuffer.Any<ProductType>());
        Monitor.Exit(_lockObj);
        return m_productsBuffer.Dequeue();
      }

      public void Dispose()
      {
        m_AutoResetEvent.Dispose();
      }

      private IProductFactory<ProductType> m_Factory;
      private readonly Queue<ProductType> m_productsBuffer = new Queue<ProductType>();
      private readonly AutoResetEvent m_AutoResetEvent = new AutoResetEvent(false);
      private readonly object _lockObj = new object();
    }

    #endregion private
  }
  public class InstanceCreationCompletedEventArgs<Type> : EventArgs
  {
    public Type Result { get; internal set; }

    public InstanceCreationCompletedEventArgs(Type instance)
    {
      Result = instance;
    }
  }

  public interface IProductFactory<Type>
  {
    Type Create();
  }
}
