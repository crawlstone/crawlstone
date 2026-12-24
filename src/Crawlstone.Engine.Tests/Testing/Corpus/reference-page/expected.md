Module [wells](https://www.example.test/wells)

# Pump

```
pub struct Pump<V>
where
    V: Valve,
{ /* private fields */ }
```

#### stroke integer

Call `lift(depth, weight)` once for each stroke.

### The locking clause

Only one hand at a time may move the handle.

| Class | Stroke |
| --- | --- |
| p-1 | 10 cm |
| p-2 | 20 cm |
| `p-3` | 30 cm |

1. Open the valve.
2. Move the handle.

![The pump house](https://www.example.test/i.png)

The pump house by the river, seen from the bridge in the spring of 1911.
