# Install the client

The client needs Python 3.10 or newer. Pick your package manager.

```shell
$ pip install lumen-client
```

```shell
$ uv add lumen-client
```

## Your first request

```python
from lumen import Client

with Client(token="example") as client:
    for lamp in client.lamps():
        print(lamp.name,   lamp.watts)
```

Call `client.close()` yourself when you don't use `with`.

```json
{
  "name": "desk",
  "watts": 8
}
```

Warning

Keep the token out of your code. Read it from LUMEN\_TOKEN.

[Next: signing in →](https://docs.example.test/en/auth#tokens)
