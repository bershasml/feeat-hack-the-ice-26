import argparse
from ipaddress import IPv4Address, IPv4Network

import uvicorn

from server import create_app

PRIVATE_NETWORKS = tuple(IPv4Network(network) for network in (
    "127.0.0.0/8", "10.0.0.0/8", "172.16.0.0/12", "192.168.0.0/16",
))


def main():
    parser = argparse.ArgumentParser(description="Демонстрационный сервер Бюро улыбок")
    parser.add_argument("host", nargs="?", default="127.0.0.1", help="IPv4-адрес ноутбука в локальной сети")
    parser.add_argument("--port", type=int, default=8000)
    arguments = parser.parse_args()
    try:
        host = IPv4Address(arguments.host)
    except ValueError:
        parser.error("Нужен IPv4-адрес")
    if not any(host in network for network in PRIVATE_NETWORKS):
        parser.error("Укажите адрес loopback или частный IPv4-адрес ноутбука")
    if not 1 <= arguments.port <= 65535:
        parser.error("Порт должен быть в диапазоне 1–65535")
    url = f"http://{host}:{arguments.port}"
    print(f"Панель: {url}/dashboard | Swagger: {url}/docs", flush=True)
    print("Токен панели хранится в .data/dashboard-token.txt", flush=True)
    uvicorn.run(create_app(), host=str(host), port=arguments.port, proxy_headers=False, access_log=False,
                workers=1, timeout_keep_alive=3, backlog=128, h11_max_incomplete_event_size=16 * 1024)


if __name__ == "__main__":
    main()
