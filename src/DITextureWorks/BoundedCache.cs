using System;
using System.Collections.Generic;
namespace DITextureWorks;
public sealed record CacheSnapshot(int Entries,long Bytes,long Hits,long Misses);
// LRU bounds account for cached source bytes or decoded pixel bytes, not total process memory.
public sealed class BoundedCache<T>
{
 readonly int entryLimit;readonly long byteLimit;readonly object gate=new();
 readonly Dictionary<string,LinkedListNode<(string Key,T Value,long Bytes)>> entries=new(StringComparer.Ordinal);
 readonly LinkedList<(string Key,T Value,long Bytes)> lru=new();long bytes,hits,misses,generation;
 public BoundedCache(int entryLimit,long byteLimit){if(entryLimit<1||byteLimit<1)throw new ArgumentOutOfRangeException();this.entryLimit=entryLimit;this.byteLimit=byteLimit;}
 public CacheSnapshot Snapshot{get{lock(gate)return new(entries.Count,bytes,hits,misses);}}
 public void Clear(){lock(gate){entries.Clear();lru.Clear();bytes=hits=misses=0;generation++;}}
 public T GetOrAdd(string key,Func<T> load,Func<T,long> size)
 {
  long version;
  lock(gate){version=generation;if(entries.TryGetValue(key,out var node)){hits++;lru.Remove(node);lru.AddFirst(node);return node.Value.Value;}misses++;}
  T value=load();long weight=size(value);if(weight<0)throw new InvalidOperationException("Invalid cache weight");
  if(weight>byteLimit)return value;
  lock(gate)
  {
   if(version!=generation)return value;
   if(entries.TryGetValue(key,out var existing)){lru.Remove(existing);lru.AddFirst(existing);return existing.Value.Value;}
   while(lru.Last!=null&&(entries.Count>=entryLimit||bytes>byteLimit-weight)){var old=lru.Last;bytes-=old.Value.Bytes;entries.Remove(old.Value.Key);lru.RemoveLast();}
   var added=lru.AddFirst((key,value,weight));entries.Add(key,added);bytes+=weight;
  }
  return value;
 }
}
