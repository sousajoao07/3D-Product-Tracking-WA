from opcua import Server,uamethod, ua
import requests
from fastapi import FastAPI
from models import Log, Test
import time
from datetime import datetime
import threading
import json

app = FastAPI()

@app.get('/')
async def root():
    return {"Hello":"World"}

@app.post('/api/v1/registerLog')
def register_log(log : Log):

    try:
        #Register in OPC UA Server
        try:

            logsChildren = logs.get_children()
            ipAddressAlreadyExists = False

            for node in logsChildren:
                if node.get_display_name().Text == log.ip_address:
                    IPAddress = node
                    ipAddressAlreadyExists = True

            if not ipAddressAlreadyExists:
                IPAddress = logs.add_object(addspace, log.ip_address)
                
            timestampString = datetime.now().strftime("%Y-%m-%dT%H:%M:%S")
            TimeStamp = IPAddress.add_object(addspace, timestampString)
            TimeStamp.add_variable(addspace,"Angle", log.angle)
            TimeStamp.add_variable(addspace,"RSSI", log.rssi)
            TimeStamp.add_variable(addspace,"TagEPC", log.tag_epc)

            resultOPC = 201
        except Exception as e:
            print(e)
            resultOPC = 500

        #Register in Web Server
        try:
            payload = {
                'rssi': log.rssi,
                'ipAddress': log.ip_address,
                'angle': log.angle,
                'tagEPC': log.tag_epc
            }
            print("Payload:",payload)
            result = requests.post('https://localhost:7168/api/logs',json=payload, verify=False)
            print("HTTP Result:",result.json())
            resultHTTP = 201
        except Exception as e:
            print(e)
            resultHTTP = 500
        
        return {"opc_result" : resultOPC, "http_result" : resultHTTP}
    except Exception as e:
        print(e)
        return {"error" : e.__cause__}

def start_server():
    server.start()
    print("Server started at {}".format(url))

try:
    server = Server()

    url = "opc.tcp://localhost:4840"
    server.set_endpoint(url)

    name = "OPCUA_SIMULATION_SERVER"
    addspace = server.register_namespace(name)

    node = server.get_objects_node()
    logs = node.add_object(addspace, "Logs")

    t1 = threading.Thread(target=start_server)
    t1.start()
        
except KeyboardInterrupt:
    server.stop()
    print("server stopped at {}".format(url))

    
    