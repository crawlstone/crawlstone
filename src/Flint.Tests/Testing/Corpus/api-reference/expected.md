# lumen.Client

***class* `Client`(*token*, *timeout=10*)**

A connection to the lamp service.

**Parameters**

- **token** (*str*) – the access token
- **timeout** (*float*) – seconds to wait

**Raises**

`LumenError` when the token is refused.

| Method | Returns |
| --- | --- |
| [`lamps()`](https://www.example.test/api-reference/page#lamps) | an iterator of `Lamp` |
| `close()` | nothing |

```
>>> Client("t").lamps()
<generator object>
```

Values outside $0 \le x \le 1$ are refused[\[1\]](https://www.example.test/api-reference/page#fn1).

[1] Since version 2.
