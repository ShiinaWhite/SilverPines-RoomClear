"""Track proof dependencies, including transitive cache hits, during generation."""
import collections,functools
class ResourceScope:
    def __init__(self):
        self.current=None;self.enabled=True;self.stack=[];self.owners=collections.defaultdict(set);self.unscoped=set()
    def note(self,name):
        for capture in self.stack:capture.add(name)
        if self.enabled:
            if self.current is None:self.unscoped.add(name)
            else:self.owners[name].update(self.current)
    def proof(self,fn):
        @functools.lru_cache(maxsize=8192)
        def evaluate(*args):
            capture=set();self.stack.append(capture)
            try:return fn(*args),frozenset(capture)
            finally:self.stack.pop()
        @functools.wraps(fn)
        def wrapped(*args):
            result,dependencies=evaluate(*args)
            for name in dependencies:self.note(name)
            return result
        return wrapped
