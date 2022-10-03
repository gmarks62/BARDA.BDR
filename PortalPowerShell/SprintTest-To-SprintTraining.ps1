cd D:\Development_New\HHS\Repo\BARDA.BDR

#Switch to Dev Branch
git checkout Sprint-Test

pac auth create -u https://bardasprinttest.crm9.dynamics.com
#pac auth create -u https://bardasprinttest.crm9.dynamics.com

#pac paportal list

pac paportal download --path Portal -id 7b138792-1090-45b6-9241-8f8d96d8c372 --overwrite
git add .
git commit -m "Downloaded latest from Sprint-Test"
git push

#Switch to the Test Brach
git checkout Sprint-Training

#Merge from Dev to Test
git merge -X theirs Sprint-Test
git add .
git commit -m "Updated from Sprint-Test"
git push

#Connect to Test
pac auth create -u https://bardasprinttraining.crm9.dynamics.com

#Upload to Test
pac paportal upload --path Portal/barda-portal --deploymentProfile sprinttraining

#Hello World
